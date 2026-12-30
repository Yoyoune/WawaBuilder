using System.Text;
using System.Text.Json.Nodes;

namespace WawaSync;

/// <summary>
/// WawaSync --avis &lt;folder&gt; (2026-12-30): one review file per wanted notice of the game (the « Avis de recherche » page of the
/// wiki, written by hand in data\wiki.json « avis »): its spells, its behaviour tree and its summons at the grade Jondo uses,
/// with the same sheets as --relecture. Reads only; writes nothing in WawaBuilder. Not during an Installer.ps1 run.
/// </summary>
public sealed partial class Sorts
{
    public int ExecuterAvis(string dossier)
    {
        string content = Path.Combine(o.Client, "Dofus_Data", "StreamingAssets", "Content");
        Charger(Path.Combine(o.Jondo, "bases", "world.db"), content, Path.Combine(content, "I18n", "fr.bin"));
        ChargerSortsAutomatiques(Path.Combine(o.Jondo, "datos", "nos_ajouts_sorts_automatiques.json"));
        ChargerMonstres();
        ChargerRaces(content);
        var wiki = JsonNode.Parse(File.ReadAllText(Path.Combine(o.Sortie, "data", "wiki.json")))!["avis"]!.AsArray();
        var anciens = wiki.ToDictionary(a => (int)a!["monsterId"], a => (string)a!["text"]);
        var avis = JsonNode.Parse(File.ReadAllText(Path.Combine(o.Jondo, "datos", "nos_ajouts_familiers.json")))!["avis"]!.AsArray();
        Directory.CreateDirectory(dossier);
        foreach (var f in Directory.GetFiles(dossier, "*.txt")) File.Delete(f);
        foreach (var a in avis)
        {
            int id = (int)a!["monstre"];
            if (!monstres.ContainsKey(id)) { Ligne($"  ATTENTION {id} : pas dans Jondo"); continue; }
            var sb = new StringBuilder();
            sb.AppendLine($"=== {a["nom"]} — zone : {a["zone"]} — {(anciens.ContainsKey(id) ? "page existante" : "PAGE A ECRIRE")}");
            if (anciens.TryGetValue(id, out var t)) sb.AppendLine("--- Texte actuel :").AppendLine(t);
            var vus = new HashSet<(int, int)>(); var comportements = new Dictionary<int, int>();
            FicheMonstre(sb, id, "AVIS", vus, comportements);
            var file = new Queue<(int id, int par, int prof)>(InvocationsDe(id).Select(s => (s, id, 1)));
            var invoques = new HashSet<int> { id };
            while (file.Count > 0)
            {
                var (s, par, prof) = file.Dequeue();
                if (!monstres.ContainsKey(s) || !invoques.Add(s)) continue;
                FicheMonstre(sb, s, $"INVOCATION de #{par} {NomMonstre(par)}", vus, comportements);
                if (prof < 3) foreach (var s2 in InvocationsDe(s)) file.Enqueue((s2, s, prof + 1));
            }
            // every ability in detail, with who it touches, on what condition, and how often it may come back
            foreach (int qui in invoques)
            {
                if (!monstres.TryGetValue(qui, out var m)) continue;
                sb.AppendLine().AppendLine($"=== Sorts détaillés de #{qui} {NomMonstre(qui)}");
                foreach (var (sort, grade) in m.Liste)
                {
                    var g = GradeDe(sort, grade);
                    if (g == null) continue;
                    string relance = "";
                    Requete($"SELECT MinCastInterval, InitialCooldown FROM SpellLevels WHERE SpellId={sort} AND Grade={g.Numero}", r =>
                        relance = $"relance {(r.IsDBNull(0) ? 0 : r.GetInt32(0))}, premiere fois au bout de {(r.IsDBNull(1) ? 0 : r.GetInt32(1))} tour(s)");
                    sb.AppendLine($"  « {NomSort(sort)} » [{sort} g{g.Numero}] {relance}");
                    ArbreLisible(sb, sort, g.Numero, "      ", 0, new HashSet<(int, int)> { (sort, g.Numero) });
                }
            }
            File.WriteAllText(Path.Combine(dossier, $"{id}.txt"), sb.ToString(), new UTF8Encoding(false));
        }
        Ligne($"Avis de recherche : {avis.Count} fiches dans {dossier}, {avis.Count(a => !anciens.ContainsKey((int)a!["monstre"]))} page(s) absentes du wiki");
        return 0;
    }
}
