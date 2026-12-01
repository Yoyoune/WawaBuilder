using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using ClosedXML.Excel;

// ListesExcel : WawaBuilder (data/items.json + data/sets.json, i.e. what the builder shows) -> Excel
//   onglet 1 "Panoplies"           : une ligne par panoplie, rangées par niveau
//   onglet 2 "Items sans panoplie" : objets hors panoplie, armes exclues (elles ont leur onglet)
//   onglet 3 "Armes hors panoplie" : armes hors panoplie
// ListesExcel [--builder <dossier WawaBuilder>] [--sortie <fichier.xlsx>]

Console.OutputEncoding = Encoding.UTF8;
string builder = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", ".."));
string sortie = @"D:\Dofus 3\WawaBuilder - Panoplies et objets.xlsx";
for (int i = 0; i < args.Length; i++)
{
    if (args[i] == "--builder" && i + 1 < args.Length) builder = Path.GetFullPath(args[++i]);
    else if (args[i] == "--sortie" && i + 1 < args.Length) sortie = Path.GetFullPath(args[++i]);
    else { Console.Error.WriteLine("ListesExcel [--builder <dossier WawaBuilder>] [--sortie <fichier.xlsx>]"); return 2; }
}
string itemsJson = Path.Combine(builder, "data", "items.json"), setsJson = Path.Combine(builder, "data", "sets.json");
if (!File.Exists(itemsJson) || !File.Exists(setsJson)) { Console.Error.WriteLine("data/items.json ou data/sets.json introuvable dans " + builder); return 1; }

var lecture = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
var objets = JsonSerializer.Deserialize<List<Objet>>(File.ReadAllText(itemsJson), lecture);
var panoplies = JsonSerializer.Deserialize<List<Panoplie>>(File.ReadAllText(setsJson), lecture);
var parId = objets.ToDictionary(o => o.Id);
var fr = StringComparer.Create(new CultureInfo("fr-FR"), true);
string dateDonnees = File.GetLastWriteTime(itemsJson).ToString("dd/MM/yyyy HH:mm");
const int PremierIdAjouts = 910001;

using var wb = new XLWorkbook();
wb.Style.Font.FontName = "Arial";
wb.Style.Font.FontSize = 10;

// ---------- 1. Panoplies ----------
var colonnesEmplacement = new (string slot, string titre)[]
{
    ("coiffe", "Coiffe"), ("cape", "Cape"), ("amulette", "Amulette"), ("anneau", "Anneau(x)"), ("ceinture", "Ceinture"),
    ("bottes", "Bottes"), ("arme", "Arme(s)"), ("bouclier", "Bouclier"), ("familier", "Familier"), ("dofus", "Dofus"),
};
var piecesPano = panoplies.ToDictionary(p => p.Id, p => p.ItemIds.Where(parId.ContainsKey).Select(i => parId[i]).ToList());
var slotsPresents = colonnesEmplacement.Where(c => piecesPano.Values.Any(l => l.Any(o => o.Slot == c.slot))).ToList();
var ws1 = wb.Worksheets.Add("Panoplies");
var entetes1 = new List<string> { "Niveau", "ID", "Panoplie", "Nb pièces" };
entetes1.AddRange(slotsPresents.Select(c => c.titre));
entetes1.Add("Bonus panoplie complète");
Entetes(ws1, entetes1);
int ligne = 2;
foreach (var p in panoplies.Select(p => (p, niveau: piecesPano[p.Id].Count > 0 ? piecesPano[p.Id].Max(o => o.Level) : 0))
                           .OrderBy(x => x.niveau).ThenBy(x => x.p.Name, fr))
{
    var pieces = piecesPano[p.p.Id];
    int c = 1;
    ws1.Cell(ligne, c++).Value = p.niveau;
    ws1.Cell(ligne, c++).Value = p.p.Id;
    ws1.Cell(ligne, c++).Value = p.p.Name;
    ws1.Cell(ligne, c++).Value = pieces.Count;
    foreach (var (slot, _) in slotsPresents)
        ws1.Cell(ligne, c++).Value = string.Join(" / ", pieces.Where(o => o.Slot == slot).OrderBy(o => o.Name, fr)
            .Select(o => o.Level != p.niveau ? $"{o.Name} (nv {o.Level})" : o.Name));
    ws1.Cell(ligne, c++).Value = string.Join(", ", BonusComplet(p.p).Select(Texte));
    ligne++;
}
Finir(ws1, "Panoplies", entetes1.Count, ligne - 1, new[] { "Bonus panoplie complète" }, 90);
Note(ws1, "A1", "Niveau de la pièce la plus haute de la panoplie (comme dans le builder). Quand une pièce a un autre niveau, il est indiqué après son nom.");
Note(ws1, "C1", $"Les {panoplies.Count} panoplies présentes dans WawaBuilder (données du {dateDonnees}), rangées par niveau puis par nom.");
Note(ws1, ColonneLettre(entetes1.Count) + "1", "Bonus quand toutes les pièces sont équipées (bonus des paliers inférieurs non listés).");

// ---------- 2. Items sans panoplie (hors armes) ----------
var sansPano = objets.Where(o => o.ItemSetId <= 0).ToList();
var ws2 = wb.Worksheets.Add("Items sans panoplie");
var entetes2 = new List<string> { "Niveau", "ID", "Nom", "Emplacement", "Type", "Effets", "Effet spécial", "Origine" };
Entetes(ws2, entetes2);
ligne = 2;
foreach (var o in sansPano.Where(o => o.Slot != "arme").OrderBy(o => o.Level).ThenBy(o => OrdreEmplacement(o)).ThenBy(o => o.Name, fr))
{
    ws2.Cell(ligne, 1).Value = o.Level;
    ws2.Cell(ligne, 2).Value = o.Id;
    ws2.Cell(ligne, 3).Value = o.Name;
    ws2.Cell(ligne, 4).Value = Emplacement(o);
    ws2.Cell(ligne, 5).Value = o.TypeName;
    EcrireEffets(ws2.Cell(ligne, 6), o, o.Effects);
    ws2.Cell(ligne, 7).Value = EffetSpecial(o);
    ws2.Cell(ligne, 8).Value = o.Id >= PremierIdAjouts ? "Nos ajouts (Wakfu)" : "Officiel";
    ligne++;
}
Finir(ws2, "ItemsSansPanoplie", entetes2.Count, ligne - 1, new[] { "Effets", "Effet spécial" }, 70);
Note(ws2, "C1", $"Objets de WawaBuilder qui n'appartiennent à aucune panoplie (données du {dateDonnees}), armes exclues : elles sont dans l'onglet « Armes hors panoplie ». Rangés par niveau, puis emplacement, puis nom.");
Note(ws2, "H1", $"Nos ajouts (Wakfu) = objets importés de Wakfu (ids {PremierIdAjouts} et plus), dont les effets ne sont pas encore définis.");

// ---------- 3. Armes hors panoplie ----------
var ws3 = wb.Worksheets.Add("Armes hors panoplie");
var entetes3 = new List<string> { "Niveau", "ID", "Nom", "Type", "PA", "Portée min", "Portée max", "Critique", "Bonus critique", "Utilisations par tour", "Dégâts", "Caractéristiques", "Effet spécial", "Origine" };
Entetes(ws3, entetes3);
ligne = 2;
foreach (var o in sansPano.Where(o => o.Slot == "arme").OrderBy(o => o.Level).ThenBy(o => o.TypeName, fr).ThenBy(o => o.Name, fr))
{
    ws3.Cell(ligne, 1).Value = o.Level;
    ws3.Cell(ligne, 2).Value = o.Id;
    ws3.Cell(ligne, 3).Value = o.Name;
    ws3.Cell(ligne, 4).Value = o.TypeName;
    if (o.ApCost is int pa) ws3.Cell(ligne, 5).Value = pa;
    if (o.MinRange is int pmin) ws3.Cell(ligne, 6).Value = pmin;
    if (o.WeaponRange is int pmax) ws3.Cell(ligne, 7).Value = pmax;
    if (o.CriticalHitProbability is int cc) { ws3.Cell(ligne, 8).Value = cc / 100.0; ws3.Cell(ligne, 8).Style.NumberFormat.Format = "0%"; }
    if (o.CriticalHitBonus is int bc) { ws3.Cell(ligne, 9).Value = bc; ws3.Cell(ligne, 9).Style.NumberFormat.Format = "+0;-0;0"; }
    if (o.MaxCastPerTurn is int ut) ws3.Cell(ligne, 10).Value = ut;
    ws3.Cell(ligne, 11).Value = string.Join(", ", o.Effects.Where(EstJetArme).Select(Texte));
    EcrireEffets(ws3.Cell(ligne, 12), o, o.Effects.Where(e => !EstJetArme(e)).ToList());
    ws3.Cell(ligne, 13).Value = EffetSpecial(o);
    ws3.Cell(ligne, 14).Value = o.Id >= PremierIdAjouts ? "Nos ajouts (Wakfu)" : "Officiel";
    ligne++;
}
Finir(ws3, "ArmesHorsPanoplie", entetes3.Count, ligne - 1, new[] { "Dégâts", "Caractéristiques", "Effet spécial" }, 55);
Note(ws3, "C1", $"Armes de WawaBuilder qui n'appartiennent à aucune panoplie (données du {dateDonnees}), rangées par niveau, puis type, puis nom.");
Note(ws3, "K1", "Jets de l'arme (dégâts, vol, soin, poussée, retrait PA/PM), sans les bonus du personnage.");

wb.Worksheet(1).SetTabActive();
try { wb.SaveAs(sortie); }
catch (IOException ex) { Console.Error.WriteLine($"Impossible d'écrire {sortie} (fichier ouvert dans Excel ?) : {ex.Message}"); return 1; }
Console.WriteLine($"{sortie}");
Console.WriteLine($"  Panoplies : {panoplies.Count} lignes");
Console.WriteLine($"  Items sans panoplie : {sansPano.Count(o => o.Slot != "arme")} lignes");
Console.WriteLine($"  Armes hors panoplie : {sansPano.Count(o => o.Slot == "arme")} lignes");
return 0;

// ---------- helpers ----------
static void Entetes(IXLWorksheet ws, List<string> titres)
{
    for (int i = 0; i < titres.Count; i++) ws.Cell(1, i + 1).Value = titres[i];
}

static void Finir(IXLWorksheet ws, string nomTable, int nbCol, int derniereLigne, string[] colonnesLongues, double largeurLongue)
{
    var table = ws.Range(1, 1, Math.Max(derniereLigne, 2), nbCol).CreateTable(nomTable);
    table.Theme = XLTableTheme.TableStyleMedium2;
    table.ShowAutoFilter = true;
    var entete = ws.Row(1);
    entete.Style.Font.Bold = true;
    entete.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
    entete.Style.Alignment.WrapText = true;
    ws.SheetView.FreezeRows(1);
    ws.Range(2, 1, Math.Max(derniereLigne, 2), nbCol).Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
    for (int c = 1; c <= nbCol; c++)
    {
        var col = ws.Column(c);
        string titre = ws.Cell(1, c).GetString();
        if (colonnesLongues.Contains(titre))
        {
            col.Width = largeurLongue;
            ws.Range(2, c, Math.Max(derniereLigne, 2), c).Style.Alignment.WrapText = true;
        }
        else
        {
            col.AdjustToContents(1, Math.Min(derniereLigne, 400));
            col.Width = Math.Clamp(col.Width + 2, 8, 45);
            if (col.Width >= 45) ws.Range(2, c, Math.Max(derniereLigne, 2), c).Style.Alignment.WrapText = true;
        }
        if (titre is "Niveau" or "ID" or "Nb pièces" or "PA" or "Portée min" or "Portée max" or "Critique" or "Bonus critique" or "Utilisations par tour")
            ws.Range(1, c, Math.Max(derniereLigne, 2), c).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
    }
    ws.Row(1).Height = 28;
    // Data rows get NO explicit height: Excel then sizes each row to its wrapped text when it opens the file
    // (ClosedXML's Rows().AdjustToContents() ignores wrapping and froze every row at one line).
}

static void Note(IXLWorksheet ws, string cellule, string texte)
{
    var note = ws.Cell(cellule).GetComment();
    note.AddText(texte);
    note.Style.Size.SetAutomaticSize();
}

static string ColonneLettre(int n) => XLHelper.GetColumnLetterFromNumber(n);

static void EcrireEffets(IXLCell cellule, Objet o, List<Effet> effets)
{
    if (effets.Count == 0 && o.Id >= PremierIdAjouts && string.IsNullOrEmpty(o.SpecialSpellDescription))
    {
        cellule.Value = "effets pas encore définis";
        cellule.Style.Font.Italic = true;
        cellule.Style.Font.FontColor = XLColor.Gray;
        return;
    }
    cellule.Value = string.Join(", ", effets.Select(Texte));
}

static string EffetSpecial(Objet o) =>
    string.IsNullOrEmpty(o.SpecialSpellDescription) ? "" :
    string.IsNullOrEmpty(o.SpecialSpellName) ? o.SpecialSpellDescription : $"{o.SpecialSpellName} : {o.SpecialSpellDescription}";

static List<Effet> BonusComplet(Panoplie p)
{
    // bonuses[n-1] = bonus with n pieces; the full set is the tier of its piece count, else the last filled tier
    if (p.Bonuses == null || p.Bonuses.Count == 0) return new();
    int n = p.ItemIds.Count;
    if (n >= 1 && n <= p.Bonuses.Count && p.Bonuses[n - 1]?.Count > 0) return p.Bonuses[n - 1];
    return p.Bonuses.LastOrDefault(t => t?.Count > 0) ?? new();
}

static string Emplacement(Objet o) => o.Slot switch
{
    "coiffe" => "Coiffe", "cape" => "Cape", "amulette" => "Amulette", "anneau" => "Anneau", "ceinture" => "Ceinture",
    "bottes" => "Bottes", "bouclier" => "Bouclier", "arme" => "Arme",
    "familier" => o.TypeId is 331 or 332 or 333 ? "Monture" : o.TypeId == 121 ? "Montilier" : "Familier",
    "dofus" => o.TypeId == 151 ? "Trophée" : o.TypeId == 217 ? "Prysmaradite" : "Dofus",
    _ => o.Slot,
};

static int OrdreEmplacement(Objet o) => Emplacement(o) switch
{
    "Coiffe" => 0, "Cape" => 1, "Amulette" => 2, "Anneau" => 3, "Ceinture" => 4, "Bottes" => 5, "Bouclier" => 6,
    "Familier" => 7, "Montilier" => 8, "Monture" => 9, "Dofus" => 10, "Trophée" => 11, "Prysmaradite" => 12, _ => 13,
};

// Same wording as the builder's item cards (app.js effectHtml / stripSign / LABEL_CANONICALIZE).
static bool EstJetArme(Effet e) => (e.Label ?? "").Trim().StartsWith("(") || e.EffectId == 127;

static string Valeur(Effet e) =>
    e.Min.HasValue && e.Max.HasValue && e.Min != e.Max ? $"{e.Min} à {e.Max}" : (e.Value ?? e.Min ?? e.Max)?.ToString() ?? "";

static string Texte(Effet e)
{
    if (e.Label == "(Retrait PA)") return $"-{Valeur(e)} PA (cible)";
    if (e.EffectId == 127) return $"-{Valeur(e)} PM (cible)";
    string lab = Regex.Replace(e.Label ?? "", @"^[+\-]\s*", "").Trim();
    lab = lab switch
    {
        "Dommage" => "Dommages", "Dommage Air" => "Dommages Air", "Dommage Eau" => "Dommages Eau", "Dommage Feu" => "Dommages Feu",
        "Dommage Neutre" => "Dommages Neutre", "Dommage Terre" => "Dommages Terre", "Dommage Critiques" => "Dommages Critiques",
        "Dommage Pièges" => "Dommages Pièges", "Dommage Poussée" => "Dommages Poussée",
        "Invocation" => "Invocations", "Pod" => "Pods", "Soin" => "Soins",
        _ => lab,
    };
    if (lab.StartsWith("(") && lab.EndsWith(")")) return $"{Valeur(e)} {lab[1..^1]}";
    return $"{(e.Operator == "-" ? "-" : "+")}{Valeur(e)} {lab}";
}

sealed class Effet
{
    public int EffectId { get; set; }
    public string Label { get; set; }
    public string Operator { get; set; }
    public int? Value { get; set; }
    public int? Min { get; set; }
    public int? Max { get; set; }
}

sealed class Objet
{
    public int Id { get; set; }
    public string Name { get; set; }
    public int Level { get; set; }
    public int TypeId { get; set; }
    public string TypeName { get; set; }
    public string Slot { get; set; }
    public int ItemSetId { get; set; }
    public List<Effet> Effects { get; set; } = new();
    public string SpecialSpellName { get; set; }
    public string SpecialSpellDescription { get; set; }
    public int? ApCost { get; set; }
    public int? MinRange { get; set; }
    public int? WeaponRange { get; set; }
    public int? CriticalHitProbability { get; set; }
    public int? CriticalHitBonus { get; set; }
    public int? MaxCastPerTurn { get; set; }
}

sealed class Panoplie
{
    public int Id { get; set; }
    public string Name { get; set; }
    public List<int> ItemIds { get; set; } = new();
    public List<List<Effet>> Bonuses { get; set; } = new();
}
