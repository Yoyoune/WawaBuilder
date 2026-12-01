using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using ClosedXML.Excel;

/// <summary>
/// ListesExcel --rouges &lt;fichier.xlsx&gt; [--appliquer]
/// Reads an Excel made by this tool in which the user marked in red (red fill or red text) what must leave
/// the builder, finds the ids back, and (with --appliquer) adds them to outils\WawaSync\exclusions.json,
/// which WawaSync reads at every sync:
///   - "Panoplies": a red row (Niveau / ID / Panoplie / Nb pièces cell) = the set and all its pieces;
///     a red piece cell alone = that piece;
///   - "Items sans panoplie" and "Items Wakfu" (one column per type): a red non-empty cell = that item, found by
///     name + type (column) + level (column A), or by the id in parentheses on the Wakfu tab;
///   - "Armes hors panoplie": a red row = that weapon (ID column).
/// Red empty cells are ignored.
/// </summary>
static class Rouges
{
    sealed record Trouve(int Id, string Nom, string Onglet);

    public static int Executer(string xlsx, string builder, bool appliquer, List<Objet> objets, List<Panoplie> panoplies)
    {
        if (!File.Exists(xlsx)) { Console.Error.WriteLine("Fichier introuvable : " + xlsx); return 1; }
        // work on a copy: the file may still be open in Excel
        string copie = Path.Combine(Path.GetTempPath(), $"wawabuilder_rouges_{Guid.NewGuid():N}.xlsx");
        File.Copy(xlsx, copie, true);
        try { return Lire(copie, xlsx, builder, appliquer, objets, panoplies); }
        finally { try { File.Delete(copie); } catch { } }
    }

    static int Lire(string copie, string xlsx, string builder, bool appliquer, List<Objet> objets, List<Panoplie> panoplies)
    {
        var parId = objets.ToDictionary(o => o.Id);
        var panoParId = panoplies.ToDictionary(p => p.Id);
        var panosRouges = new SortedDictionary<int, string>();
        var objetsRouges = new SortedDictionary<int, Trouve>();
        var problemes = new List<string>();
        int videsIgnorees = 0;
        using var wb = new XLWorkbook(copie);

        // ---------- Panoplies ----------
        if (wb.TryGetWorksheet("Panoplies", out var ws1))
        {
            var cols = Colonnes(ws1);
            int cId = cols.GetValueOrDefault("ID"), cNom = cols.GetValueOrDefault("Panoplie");
            var cellesLigne = new[] { cols.GetValueOrDefault("Niveau"), cId, cNom, cols.GetValueOrDefault("Nb pièces") }.Where(c => c > 0).ToArray();
            var colsPieces = cols.Where(kv => kv.Key is not ("Niveau" or "ID" or "Panoplie" or "Nb pièces" or "Bonus panoplie complète")).Select(kv => kv.Value).ToList();
            int derniere = ws1.LastRowUsed()?.RowNumber() ?? 1;
            for (int r = 2; r <= derniere; r++)
            {
                if (cId == 0 || !int.TryParse(ws1.Cell(r, cId).GetString(), out var sid)) continue;
                string nomPano = panoParId.TryGetValue(sid, out var pp) ? pp.Name : ws1.Cell(r, cNom).GetString();
                if (cellesLigne.Any(c => EstRouge(ws1.Cell(r, c)))) { panosRouges[sid] = nomPano; continue; }
                foreach (var c in colsPieces)
                {
                    var cell = ws1.Cell(r, c);
                    if (!EstRouge(cell)) continue;
                    string texte = cell.GetString();
                    if (string.IsNullOrWhiteSpace(texte)) { videsIgnorees++; continue; }
                    foreach (var morceau in texte.Split(" / "))
                    {
                        string nom = Regex.Replace(morceau.Trim(), @"\s*\(nv \d+\)$", "");
                        var pieces = pp?.ItemIds.Where(parId.ContainsKey).Select(i => parId[i]).Where(o => o.Name == nom).ToList() ?? new();
                        if (pieces.Count == 0) problemes.Add($"Panoplies ligne {r} : pièce « {nom} » introuvable dans {nomPano}");
                        foreach (var o in pieces) objetsRouges[o.Id] = new Trouve(o.Id, o.Name, $"Panoplies (pièce de {nomPano})");
                    }
                }
            }
        }
        else problemes.Add("onglet « Panoplies » absent");

        // ---------- grids: one column per type ----------
        var horsPano = objets.Where(o => o.ItemSetId <= 0).ToList();
        Grille(wb, "Items sans panoplie", horsPano.Where(o => o.Id < 910001 && o.Slot != "arme").ToList(), false, objetsRouges, problemes, ref videsIgnorees);
        Grille(wb, "Items Wakfu", objets.Where(o => o.Id >= 910001).ToList(), true, objetsRouges, problemes, ref videsIgnorees);

        // ---------- Armes hors panoplie ----------
        if (wb.TryGetWorksheet("Armes hors panoplie", out var ws3))
        {
            var cols = Colonnes(ws3);
            int cId = cols.GetValueOrDefault("ID");
            int derniere = ws3.LastRowUsed()?.RowNumber() ?? 1, derniereCol = ws3.LastColumnUsed()?.ColumnNumber() ?? 1;
            for (int r = 2; r <= derniere; r++)
            {
                bool rouge = false;
                for (int c = 1; c <= derniereCol && !rouge; c++) rouge = EstRouge(ws3.Cell(r, c));
                if (!rouge) continue;
                if (cId == 0 || !int.TryParse(ws3.Cell(r, cId).GetString(), out var id)) { problemes.Add($"Armes ligne {r} : pas d'ID lisible"); continue; }
                objetsRouges[id] = new Trouve(id, parId.TryGetValue(id, out var o) ? o.Name : ws3.Cell(r, 3).GetString(), "Armes hors panoplie");
            }
        }

        // ---------- report ----------
        Console.WriteLine($"Marques rouges lues dans {xlsx}");
        Console.WriteLine($"  Panoplies en rouge : {panosRouges.Count} (retirées avec toutes leurs pièces : {panosRouges.Keys.Sum(id => panoParId.TryGetValue(id, out var p) ? p.ItemIds.Count : 0)} objets)");
        foreach (var g in objetsRouges.Values.GroupBy(t => t.Onglet.StartsWith("Panoplies") ? "Panoplies (pièces seules)" : t.Onglet))
            Console.WriteLine($"  Objets en rouge, onglet {g.Key} : {g.Count()}");
        Console.WriteLine($"  Cases rouges vides ignorées : {videsIgnorees}");
        if (problemes.Count > 0)
        {
            Console.WriteLine($"  À vérifier ({problemes.Count}) :");
            foreach (var p in problemes.Take(40)) Console.WriteLine("    " + p);
        }

        string fichierExclusions = Path.Combine(builder, "outils", "WawaSync", "exclusions.json");
        var ex = File.Exists(fichierExclusions)
            ? JsonSerializer.Deserialize<FichierExclusions>(File.ReadAllText(fichierExclusions), new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            : new FichierExclusions();
        string raison = $"marqué en rouge dans « {Path.GetFileName(xlsx)} » ({File.GetLastWriteTime(xlsx):yyyy-MM-dd})";
        int nouvPanos = 0, nouvObjets = 0;
        foreach (var (id, nom) in panosRouges)
            if (!ex.Panoplies.Any(e => e.Id == id)) { ex.Panoplies.Add(new Exclu { Id = id, Nom = nom, Raison = raison }); nouvPanos++; }
        foreach (var t in objetsRouges.Values)
            if (!ex.Objets.Any(e => e.Id == t.Id)) { ex.Objets.Add(new Exclu { Id = t.Id, Nom = t.Nom, Raison = $"{raison}, onglet {t.Onglet}" }); nouvObjets++; }
        Console.WriteLine($"  Nouveau dans exclusions.json : {nouvPanos} panoplie(s), {nouvObjets} objet(s) (déjà présents : {panosRouges.Count - nouvPanos} + {objetsRouges.Count - nouvObjets})");
        if (!appliquer) { Console.WriteLine("  (à blanc : rien n'est écrit ; relancer avec --appliquer)"); return 0; }

        ex.Panoplies = ex.Panoplies.OrderBy(e => e.Id).ToList();
        ex.Objets = ex.Objets.OrderBy(e => e.Id).ToList();
        File.WriteAllText(fichierExclusions, JsonSerializer.Serialize(ex, new JsonSerializerOptions
        {
            WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        }) + Environment.NewLine, new System.Text.UTF8Encoding(false));
        Console.WriteLine($"  Écrit : {fichierExclusions} ({ex.Panoplies.Count} panoplies, {ex.Objets.Count} objets). Lancer ensuite Synchroniser-Jondo.cmd.");
        return 0;
    }

    static void Grille(XLWorkbook wb, string onglet, List<Objet> candidats, bool idDansLeNom, SortedDictionary<int, Trouve> trouves, List<string> problemes, ref int videsIgnorees)
    {
        if (!wb.TryGetWorksheet(onglet, out var ws)) { problemes.Add($"onglet « {onglet} » absent"); return; }
        int derniere = ws.LastRowUsed()?.RowNumber() ?? 1, derniereCol = ws.LastColumnUsed()?.ColumnNumber() ?? 1;
        var types = new Dictionary<int, string>();
        for (int c = 2; c <= derniereCol; c++) types[c] = Regex.Replace(ws.Cell(1, c).GetString(), @"\s*\(\d+\)\s*$", "");
        int niveauxRouges = 0;
        for (int r = 2; r <= derniere; r++)
        {
            if (EstRouge(ws.Cell(r, 1))) niveauxRouges++;
            int.TryParse(ws.Cell(r, 1).GetString(), out var niveau);
            for (int c = 2; c <= derniereCol; c++)
            {
                var cell = ws.Cell(r, c);
                if (!EstRouge(cell)) continue;
                string texte = cell.GetString().Trim();
                if (texte.Length == 0) { videsIgnorees++; continue; }
                List<Objet> res;
                var m = Regex.Match(texte, @"\((\d+)\)$");
                if (idDansLeNom && m.Success) res = candidats.Where(o => o.Id == int.Parse(m.Groups[1].Value)).ToList();
                else res = candidats.Where(o => o.Name == texte && (o.TypeName ?? "") == types[c] && o.Level == niveau).ToList();
                if (res.Count == 0) { problemes.Add($"{onglet} {cell.Address} : « {texte} » ({types[c]}, nv {niveau}) introuvable"); continue; }
                if (res.Count > 1) problemes.Add($"{onglet} {cell.Address} : « {texte} » ({types[c]}, nv {niveau}) = {res.Count} objets homonymes, tous retirés : {string.Join(", ", res.Select(o => o.Id))}");
                foreach (var o in res) trouves[o.Id] = new Trouve(o.Id, o.Name, onglet);
            }
        }
        if (niveauxRouges > 0) problemes.Add($"{onglet} : {niveauxRouges} case(s) Niveau en rouge (colonne A), ignorées : seules les cases d'objets comptent");
    }

    static Dictionary<string, int> Colonnes(IXLWorksheet ws)
    {
        var d = new Dictionary<string, int>();
        int derniereCol = ws.LastColumnUsed()?.ColumnNumber() ?? 1;
        for (int c = 1; c <= derniereCol; c++) { var t = ws.Cell(1, c).GetString().Trim(); if (t.Length > 0) d.TryAdd(t, c); }
        return d;
    }

    /// <summary>Red fill or red text (any strong red: FF0000, C00000, ... or the legacy palette's red/dark red).</summary>
    static bool EstRouge(IXLCell cell)
    {
        var s = cell.Style;
        return (s.Fill.PatternType != XLFillPatternValues.None && Rouge(s.Fill.BackgroundColor)) || Rouge(s.Font.FontColor);
    }

    static bool Rouge(XLColor couleur)
    {
        try
        {
            if (couleur == null) return false;
            if (couleur.ColorType == XLColorType.Color) { var c = couleur.Color; return c.A > 0 && c.R >= 0x99 && c.G <= 0x66 && c.B <= 0x66; }
            if (couleur.ColorType == XLColorType.Indexed) return couleur.Indexed is 10 or 16;
        }
        catch { }
        return false;
    }
}

sealed class FichierExclusions
{
    [JsonPropertyName("commentaire")] public string Commentaire { get; set; } =
        "Exclusions de WawaBuilder, lues par WawaSync à chaque synchro. panoplies = panoplie ET toutes ses pièces retirées ; objets = objets retirés un par un (même nos objets Wakfu). Les règles générales (objets sans effet, armes sans caractéristique, panoplies sans pièce) sont dans le code.";
    [JsonPropertyName("panoplies")] public List<Exclu> Panoplies { get; set; } = new();
    [JsonPropertyName("objets")] public List<Exclu> Objets { get; set; } = new();
}

sealed class Exclu
{
    [JsonPropertyName("id")] public int Id { get; set; }
    [JsonPropertyName("nom")] public string Nom { get; set; }
    [JsonPropertyName("raison")] public string Raison { get; set; }
}
