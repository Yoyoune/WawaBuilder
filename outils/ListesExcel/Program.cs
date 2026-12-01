using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using ClosedXML.Excel;

// ListesExcel : WawaBuilder (data/items.json + data/sets.json, i.e. what the builder shows) -> Excel
//   onglet 1 "Panoplies"           : une ligne par panoplie, rangées par niveau
//   onglet 2 "Items sans panoplie" : objets officiels hors panoplie (sans armes), un type par colonne, par niveau
//   onglet 3 "Armes hors panoplie" : armes officielles hors panoplie, une ligne par arme
//   onglet 4 "Items Wakfu"         : nos objets importés de Wakfu (910001+), un type par colonne, par niveau
// ListesExcel [--builder <dossier WawaBuilder>] [--sortie <fichier.xlsx>]
// ListesExcel --rouges <fichier.xlsx> [--appliquer]   : ce qui est marqué en rouge -> outils\WawaSync\exclusions.json (voir Rouges.cs)

Console.OutputEncoding = Encoding.UTF8;
string builder = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", ".."));
string sortie = @"D:\Dofus 3\WawaBuilder - Panoplies et objets.xlsx";
string fichierRouges = null;
bool appliquer = false;
for (int i = 0; i < args.Length; i++)
{
    if (args[i] == "--builder" && i + 1 < args.Length) builder = Path.GetFullPath(args[++i]);
    else if (args[i] == "--sortie" && i + 1 < args.Length) sortie = Path.GetFullPath(args[++i]);
    else if (args[i] == "--rouges" && i + 1 < args.Length) fichierRouges = Path.GetFullPath(args[++i]);
    else if (args[i] == "--appliquer") appliquer = true;
    else { Console.Error.WriteLine("ListesExcel [--builder <dossier WawaBuilder>] [--sortie <fichier.xlsx>]\nListesExcel --rouges <fichier.xlsx> [--appliquer]"); return 2; }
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
if (fichierRouges != null) return Rouges.Executer(fichierRouges, builder, appliquer, objets, panoplies);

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

// ---------- 2. Items sans panoplie (hors armes, hors objets Wakfu) : un type par colonne ----------
// Our Wakfu imports (910001+) have their own tab (4), weapons theirs (3).
var sansPano = objets.Where(o => o.ItemSetId <= 0 && o.Id < PremierIdAjouts).ToList();
var itemsSansPano = sansPano.Where(o => o.Slot != "arme").ToList();
var ws2 = wb.Worksheets.Add("Items sans panoplie");
int lignes2 = Grille(ws2, itemsSansPano, o => o.Name, fr);
Note(ws2, "A1", $"Objets officiels de WawaBuilder qui n'appartiennent à aucune panoplie (données du {dateDonnees}), sans les armes (onglet « Armes hors panoplie ») ni nos objets Wakfu (onglet « Items Wakfu »). Une colonne par type d'objet (nombre d'objets entre parenthèses) ; les lignes vont par niveau croissant, un niveau peut prendre plusieurs lignes quand plusieurs objets d'un même type l'ont. Le filtre de la colonne Niveau isole un niveau.");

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
Note(ws3, "C1", $"Armes officielles de WawaBuilder qui n'appartiennent à aucune panoplie (données du {dateDonnees}), rangées par niveau, puis type, puis nom. Nos armes Wakfu sont dans l'onglet « Items Wakfu ».");
Note(ws3, "K1", "Jets de l'arme (dégâts, vol, soin, poussée, retrait PA/PM), sans les bonus du personnage.");

// ---------- 4. Items Wakfu (nos ajouts 910001+) : un type par colonne ----------
var wakfu = objets.Where(o => o.Id >= PremierIdAjouts).ToList();
var ws4 = wb.Worksheets.Add("Items Wakfu");
int lignes4 = Grille(ws4, wakfu, o => $"{o.Name} ({o.Id})", fr);
Note(ws4, "A1", $"Nos objets importés de Wakfu (ids {PremierIdAjouts} et plus, données du {dateDonnees}), armes comprises ; l'id est entre parenthèses après le nom. Une colonne par type d'objet (nombre d'objets entre parenthèses) ; les lignes vont par niveau croissant, un niveau peut prendre plusieurs lignes. Effets pas encore définis dans Jondo.");

wb.Worksheet(1).SetTabActive();
try { wb.SaveAs(sortie); }
catch (IOException ex) { Console.Error.WriteLine($"Impossible d'écrire {sortie} (fichier ouvert dans Excel ?) : {ex.Message}"); return 1; }
Console.WriteLine($"{sortie}");
Console.WriteLine($"  Panoplies : {panoplies.Count} lignes");
Console.WriteLine($"  Items sans panoplie : {itemsSansPano.Count} objets sur {lignes2} lignes");
Console.WriteLine($"  Armes hors panoplie : {sansPano.Count(o => o.Slot == "arme")} lignes");
Console.WriteLine($"  Items Wakfu : {wakfu.Count} objets sur {lignes4} lignes");
return 0;

// ---------- helpers ----------

/// <summary>
/// One column per item type (slot order, then type id), rows by ascending level. Each level is a block of
/// as many rows as its most numerous type; blocks are shaded alternately. Returns the number of data rows.
/// </summary>
static int Grille(IXLWorksheet ws, List<Objet> objets, Func<Objet, string> texte, StringComparer fr)
{
    var types = objets.GroupBy(o => o.TypeName ?? $"Type {o.TypeId}")
        .Select(g => (nom: g.Key, ordre: g.Min(o => OrdreSlot(o.Slot) * 1000 + Math.Min(o.TypeId, 999)), nb: g.Count()))
        .OrderBy(t => t.ordre).ThenBy(t => t.nom, fr).ToList();
    ws.Cell(1, 1).Value = "Niveau";
    for (int c = 0; c < types.Count; c++) ws.Cell(1, c + 2).Value = $"{types[c].nom} ({types[c].nb})";
    int nbCol = types.Count + 1, ligne = 2;
    bool alterne = false;
    var fond = XLColor.FromHtml("#E9EEF6");
    var bord = XLColor.FromHtml("#9AA5B5");
    foreach (var niveau in objets.Select(o => o.Level).Distinct().OrderBy(n => n))
    {
        var listes = types.Select(t => objets.Where(o => o.Level == niveau && (o.TypeName ?? $"Type {o.TypeId}") == t.nom)
            .OrderBy(o => o.Name, fr).ThenBy(o => o.Id).ToList()).ToList();
        int n = listes.Max(l => l.Count), debut = ligne;
        for (int k = 0; k < n; k++, ligne++)
        {
            ws.Cell(ligne, 1).Value = niveau;
            for (int c = 0; c < types.Count; c++)
                if (k < listes[c].Count) ws.Cell(ligne, c + 2).Value = texte(listes[c][k]);
        }
        var bloc = ws.Range(debut, 1, ligne - 1, nbCol);
        if (alterne) bloc.Style.Fill.BackgroundColor = fond;
        bloc.FirstRow().Style.Border.TopBorder = XLBorderStyleValues.Thin;
        bloc.FirstRow().Style.Border.TopBorderColor = bord;
        ws.Cell(debut, 1).Style.Font.Bold = true;
        if (n > 1) ws.Range(debut + 1, 1, ligne - 1, 1).Style.Font.FontColor = XLColor.FromHtml("#8A8A8A");
        alterne = !alterne;
    }
    int derniere = Math.Max(ligne - 1, 2);
    var entete = ws.Range(1, 1, 1, nbCol);
    entete.Style.Font.Bold = true;
    entete.Style.Font.FontColor = XLColor.White;
    entete.Style.Fill.BackgroundColor = XLColor.FromHtml("#4472C4");
    entete.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
    entete.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
    entete.Style.Alignment.WrapText = true;
    ws.Row(1).Height = 28;
    ws.Range(2, 1, derniere, nbCol).Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
    ws.Range(1, 1, derniere, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
    ws.Range(1, 1, derniere, nbCol).SetAutoFilter();
    ws.SheetView.Freeze(1, 1);
    ws.Column(1).Width = 9;
    for (int c = 2; c <= nbCol; c++)
    {
        var col = ws.Column(c);
        col.AdjustToContents(1, derniere);
        col.Width = Math.Clamp(col.Width + 2, 14, 38);
        if (col.Width >= 38) ws.Range(2, c, derniere, c).Style.Alignment.WrapText = true;
    }
    return ligne - 2;
}

static int OrdreSlot(string slot) => slot switch
{
    "coiffe" => 0, "cape" => 1, "amulette" => 2, "anneau" => 3, "ceinture" => 4, "bottes" => 5,
    "bouclier" => 6, "arme" => 7, "familier" => 8, "dofus" => 9, _ => 10,
};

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
