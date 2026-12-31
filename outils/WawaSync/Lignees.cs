using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace WawaSync;

/// <summary>
/// The two lineages of each class (asked by the user on 2026-12-25: « pour toutes les classes on crée l'encadré [...] on
/// marquera Lignée »). Writes data/lignees.json and icons/lignees/&lt;id&gt;.png from what the Installer put in Jondo:
///  - datos\nos_ajouts_lignees_classes.json: name, text, picture and ultimate of each lineage, the character levels that
///    give the grades of an ultimate (paliersUltimes);
///  - datos\nos_ajouts_lignees_copies.json: "lignees" = official spell -> the spell that takes its place in that lineage,
///    "sousSorts" = the same for the spells cast by traps and glyphs.
/// A lineage without replacement keeps the class's own spells (data/spells.json). A class whose lineages are not defined
/// yet (connectee false) is written with "aVenir": app.js shows the frame with that mention.
/// </summary>
public sealed partial class Sorts
{
    /// <summary>Spells cast by a trap or a glyph, replaced in the lineage being read (Afficher).</summary>
    Dictionary<int, int> sousSortsDeLaLignee = new();

    /// <summary>The pairs (base, variant) that spell_variants.json gives to the copies of the lineages.</summary>
    readonly List<(int baseId, int variante)> pairesDeCopies = new();

    object LigneesBuilder(List<ClasseSortie> classes, SortedSet<int> icones)
    {
        string fClasses = Path.Combine(o.Jondo, "datos", "nos_ajouts_lignees_classes.json"), fCopies = Path.Combine(o.Jondo, "datos", "nos_ajouts_lignees_copies.json");
        if (!File.Exists(fClasses) || !File.Exists(fCopies)) { Ligne("  ATTENTION lignées introuvables dans datos, lignees.json non écrit"); return null; }
        using var dClasses = JsonDocument.Parse(File.ReadAllText(fClasses)); using var dCopies = JsonDocument.Parse(File.ReadAllText(fCopies));
        var paliers = dClasses.RootElement.GetProperty("paliersUltimes").EnumerateArray().Select(x => x.GetInt32()).ToArray();
        var sortie = new SortedDictionary<int, ClasseLigneesSortie>();
        int remplacements = 0;
        foreach (var (id, nom, race) in Classes)
        {
            if (!dClasses.RootElement.GetProperty("classes").TryGetProperty(race.ToString(), out var c)) continue;
            var propres = classes.First(x => x.Id == id).Spells.SelectMany(s => new[] { s, s.Variant }).Where(s => s != null).ToList();
            var cl = new ClasseLigneesSortie();
            foreach (var l in c.GetProperty("lignees").EnumerateArray())
            {
                if (!l.GetProperty("connectee").GetBoolean()) continue;
                int lid = l.GetProperty("id").GetInt32();
                var s = new LigneeSortie { Id = lid, Name = l.GetProperty("nom").GetString(), Description = TexteDeLignee(l.GetProperty("description").GetString()) };
                sousSortsDeLaLignee = Table(dCopies.RootElement, "sousSorts", lid);

                // the ultimate: the spell of the lineage that the class does not already have
                var grades = l.GetProperty("sorts").EnumerateArray().Where(x => !x.GetProperty("parLaClasse").GetBoolean()).ToList();
                if (grades.Count > 0) s.Ultimate = Ultime(grades[0].GetProperty("sort").GetInt32(), paliers);
                if (s.Ultimate == null) Ligne($"  ATTENTION lignée {lid} ({s.Name}) : sort ultime introuvable");
                else icones.Add(s.Ultimate.IconId);

                // the official spells it replaces, and those whose text alone it changes
                var copies = Table(dCopies.RootElement, "lignees", lid);
                l.TryGetProperty("textes", out var textesLignee);
                foreach (var p in propres)
                {
                    SortSortie r = null;
                    if (copies.TryGetValue(p.Id, out int copie)) { r = Sort(copie); if (r == null) Ligne($"  ATTENTION lignée {lid} : copie {copie} de {p.Name} ({p.Id}) sans grade"); }
                    else if (textesLignee.ValueKind == JsonValueKind.Object && modeles.TryGetValue(p.Id, out var m) && textesLignee.TryGetProperty(m.desc.ToString(), out var t))
                    {
                        r = Sort(p.Id);
                        r.Description = Synchro.DescriptionSort(p.Name, t.GetString());
                    }
                    if (r == null) continue;
                    // some copies carry another icon number in Jondo only (iconeServeur of lignees-copies.json); the game shows the official one
                    if (r.IconId == 0 || r.IconId > 50000) r.IconId = p.IconId;
                    s.Spells[p.Id] = r; icones.Add(r.IconId); remplacements++;
                }
                SousEffets(s.Ultimate); foreach (var x in s.Spells.Values) SousEffets(x);   // while sousSortsDeLaLignee is the table of this lineage
                RangerLesPairesRefaites(s, classes.First(x => x.Id == id).Spells, copies);
                foreach (var k in copies.Keys.Where(k => propres.All(p => p.Id != k))) Detail($"  lignée {lid} : {k} remplacé par {copies[k]}, mais absent des sorts de la classe");

                // Bellaphone: what the Bellaura of the lineage gives inside its halo
                if (race == 21)
                {
                    int bellaura = l.GetProperty("sorts").EnumerateArray().First(x => x.GetProperty("parLaClasse").GetBoolean()).GetProperty("sort").GetInt32();
                    (s.Allies, s.AlliesText, s.Enemies, s.EnemiesText) = Halo(Bellauras.First(b => b.sort == bellaura).entree);
                }
                string image = Path.Combine(o.Ajouts ?? "", "lignees", l.GetProperty("image").GetString() ?? "");
                if (File.Exists(image))
                {
                    if (o.Icones) EcrireSiChange(Path.Combine(o.Sortie, "icons", "lignees", lid + ".png"), Png.Shrink(File.ReadAllBytes(image), 96), false);
                }
                else Ligne($"  ATTENTION lignée {lid} : image {image} introuvable");
                cl.Lineages.Add(s);
            }
            sousSortsDeLaLignee = new();
            if (cl.Lineages.Count == 0) cl.Pending = true;
            sortie[id] = cl;
            Ligne($"  {id,3} {nom,-14} " + (cl.Pending ? "lignées à venir" : string.Join(" ; ", cl.Lineages.Select(x => $"{x.Name} ({x.Spells.Count} sorts changés, ultime {x.Ultimate?.Name})"))));
        }
        Ligne($"Lignées : {sortie.Values.Sum(x => x.Lineages.Count)} lignées, {remplacements} sorts changés");
        return new { classes = sortie };
    }

    /// <summary>
    /// A lineage may pair its spells otherwise than the class (Ouginak, 2026-12-27: Molosse goes with Aboi and no longer with Mâchoire). The page
    /// shows a row per official pair, so each remade pair takes one of the official rows it comes from, in the order of the levels.
    /// </summary>
    void RangerLesPairesRefaites(LigneeSortie s, List<SortSortie> rangees, Dictionary<int, int> copies)
    {
        var rang = new Dictionary<int, int>();
        for (int i = 0; i < rangees.Count; i++) { rang[rangees[i].Id] = i; if (rangees[i].Variant != null) rang[rangees[i].Variant.Id] = i; }
        var officiel = copies.GroupBy(x => x.Value).ToDictionary(g => g.Key, g => g.First().Key);
        int Rang(int copie) => officiel.TryGetValue(copie, out int o) && rang.TryGetValue(o, out int r) && s.Spells.ContainsKey(o) ? r : -1;
        var refaites = pairesDeCopies.Where(p => Rang(p.baseId) >= 0 && Rang(p.variante) >= 0 && Rang(p.baseId) != Rang(p.variante)).ToList();
        if (refaites.Count == 0) return;
        var places = refaites.SelectMany(p => new[] { Rang(p.baseId), Rang(p.variante) }).Distinct().OrderBy(x => x).ToList();
        if (places.Count != refaites.Count || places.Any(i => rangees[i].Variant == null)) { Ligne($"  ATTENTION lignée {s.Id} : {refaites.Count} paires refaites pour {places.Count} rangées, laissées dans l'ordre officiel"); return; }
        var cartes = refaites.SelectMany(p => new[] { p.baseId, p.variante }).ToDictionary(x => x, x => s.Spells[officiel[x]]);
        var ordre = refaites.OrderBy(p => cartes[p.baseId].ObtainLevel).ThenBy(p => Rang(p.baseId)).ToList();
        for (int i = 0; i < places.Count; i++) { s.Spells[rangees[places[i]].Id] = cartes[ordre[i].baseId]; s.Spells[rangees[places[i]].Variant.Id] = cartes[ordre[i].variante]; }
        Ligne($"  lignée {s.Id} : paires refaites " + string.Join(", ", ordre.Select(p => $"{cartes[p.baseId].Name} / {cartes[p.variante].Name}")));
    }

    /// <summary>Every spell that stands for an official one in some lineage.</summary>
    HashSet<int> CopiesDesLignees()
    {
        var r = new HashSet<int>();
        string f = Path.Combine(o.Jondo, "datos", "nos_ajouts_lignees_copies.json");
        if (!File.Exists(f)) return r;
        using var d = JsonDocument.Parse(File.ReadAllText(f));
        foreach (var l in d.RootElement.GetProperty("lignees").EnumerateObject()) foreach (var p in l.Value.EnumerateObject()) r.Add(p.Value.GetInt32());
        return r;
    }

    /// <summary>The ultimate as a spell card: its five grades, given by the character level (paliersUltimes).</summary>
    SortSortie Ultime(int id, int[] paliers)
    {
        var s = Sort(id);
        if (s == null) return null;
        if (s.Grades.Count > paliers.Length) s.Grades.RemoveRange(paliers.Length, s.Grades.Count - paliers.Length);
        for (int i = 0; i < s.Grades.Count; i++) s.Grades[i].MinPlayerLevel = paliers[i];
        s.ObtainLevel = paliers[0];
        return s;
    }

    static Dictionary<int, int> Table(JsonElement racine, string cle, int lignee)
    {
        var r = new Dictionary<int, int>();
        if (racine.TryGetProperty(cle, out var t) && t.TryGetProperty(lignee.ToString(), out var l) && l.ValueKind == JsonValueKind.Object)
            foreach (var p in l.EnumerateObject()) r[int.Parse(p.Name)] = p.Value.GetInt32();
        return r;
    }

    /// <summary>The lineage's own text, without the « Sort ultime » part: the ultimate has its card beside it.</summary>
    static string TexteDeLignee(string t)
    {
        t = SansBalises(SansLiens((t ?? "").Replace("\r", "")));
        t = System.Text.RegularExpressions.Regex.Replace(t, @"\s*Sort ultime : [^\n]*", "", System.Text.RegularExpressions.RegexOptions.None);
        return t.Trim();
    }

    /// <summary>The client's chat links « {{spell,24510,1::Téléfrag}} » and its « {Alchi-Rhétorique} »: their text only.</summary>
    internal static string SansLiens(string t) =>
        string.IsNullOrEmpty(t) ? t : System.Text.RegularExpressions.Regex.Replace(System.Text.RegularExpressions.Regex.Replace(t, @"\{\{[^{}]*?::([^{}]*)\}\}", "$1"), @"\{([^{}~:]+)\}", "$1");
}

public sealed class LigneeSortie
{
    [JsonPropertyName("id")] public int Id { get; set; }
    [JsonPropertyName("name")] public string Name { get; set; }
    [JsonPropertyName("description")] public string Description { get; set; }
    [JsonPropertyName("ultimate")] public SortSortie Ultimate { get; set; }
    /// <summary>Official spell id -> the spell shown in its place while this lineage is chosen.</summary>
    [JsonPropertyName("spells")] public SortedDictionary<int, SortSortie> Spells { get; set; } = new();
    [JsonPropertyName("allies")] public List<EffetSortie> Allies { get; set; }
    [JsonPropertyName("enemies")] public List<EffetSortie> Enemies { get; set; }
    [JsonPropertyName("alliesText")] public List<string> AlliesText { get; set; }
    [JsonPropertyName("enemiesText")] public List<string> EnemiesText { get; set; }
}

public sealed class ClasseLigneesSortie
{
    [JsonPropertyName("pending")] public bool Pending { get; set; }
    [JsonPropertyName("lineages")] public List<LigneeSortie> Lineages { get; set; } = new();
}
