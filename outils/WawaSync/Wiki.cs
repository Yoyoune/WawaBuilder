using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace WawaSync;

/// <summary>
/// The dungeon wiki (asked on 2026-12-08: « Mets moi le wiki du builder pour les donjons à jour. Manque les 2 donjons de
/// la source + les nouveaux donjons issus de wakfu ... avec les mécaniques de chaque donjon monstre (vu que c'était des
/// infos du serveur 2.73). Tu mets les miniatures des monstres à jours »).
///
/// Rewrites the "normal" text of every entry of data/wiki.json "dungeons" from what Jondo does, in the 2.73 wiki's
/// layout (« ## I. Famille de monstre », one line per monster « Nom : capacités », « ## II. Boss », « Présentation »,
/// « Mécanique »), adds the dungeons listed in outils\WawaSync\wiki\donjons.json (La Source, Wakfu) and redraws
/// icons/monsters/&lt;monster id&gt;.png from the Dofus 3 pictures. "succes" and every other list of wiki.json are kept
/// as they are. No page has a "stasis" column any more: the server will have no Stasis mechanic (user, 2026-12-09),
/// and the Songe de Mériana page and the Boss Ultime / Relique de donjon / Prestige tabs were taken out the same day.
///
///  - which monsters a dungeon has: outils\WawaSync\wiki\salles-monstres.tsv, written by Nos ajouts\outils\salles-monstres
///    (Jondo's own spawn code run on a sandbox copy), bosses = Jondo's Dungeons.Bosses as that survey gives them (the
///    Dungeons table of world.db, rewritten only when the server starts, just fills a dungeon the survey gave none), or
///    the config;
///  - capacities (« Dégâts mêlée + RET PM + Invocation »): every spell the monster casts at one of the grades Jondo hands
///    out (MonsterTemplates.spells, at the highest such grade), the spells they cast and the traps/glyphs they lay
///    followed 3 levels deep;
///  - mechanics: the monster's behaviour spell (its grade's startingSpellId, a SpellLevels.Id, cast by Jondo when the
///    fight begins: what makes a boss one), read row by row with its trigger, and the texts of the config.
/// « Top grade » = the 5th at most: Jondo trims every monster to grades 1-5 (MobMember.MaxGradesPerMonster), so a 6th
/// grade and beyond (the « Aberration » of many bosses, with another starting spell) never shows in the game.
/// </summary>
public sealed partial class Sorts
{
    /// <summary>Grades Jondo hands out (Jondo.Unity.Server MobSpawnManager, MobMember.MaxGradesPerMonster).</summary>
    const int GradesJondo = 5;

    sealed class Monstre
    {
        public int Id, Race, Gfx, Niveau, Comportement;
        public readonly List<(int sort, int grade)> Liste = new();
    }

    sealed class Salle { public int Index; public bool Boss; public readonly List<int> Monstres = new(); public readonly List<List<int>> Groupes = new(); }

    sealed class DonjonJondo
    {
        public int Id, Niveau;
        public string Nom;
        public readonly List<int> Boss = new();
        public readonly List<Salle> Salles = new();
    }

    /// <summary>One wiki dungeon page as the generator writes it.</summary>
    sealed class Page
    {
        public string Nom, Groupe, Generalites, MecaniqueFamille, Complement;
        /// <summary>Name of the boss part's heading: « Boss » unless the config's « titre » says otherwise (« Titan »).</summary>
        public string Etiquette = "Boss";
        public int Niveau;
        public int? Jondo;
        public List<int> JondoIds = new();
        public int? Fiche;              // id of our dungeon sheet (« nosAjouts »), which is also its id in the game
        public List<int> Boss = new(), Monstres = new();
        public List<string> Familles;   // explicit family names (Wakfu dungeons); null = the monsters' races
    }

    readonly Dictionary<int, Monstre> monstres = new();
    readonly Dictionary<long, long> nomsRaces = new();
    readonly Dictionary<int, (int sort, int grade)> niveauxDeSort = new();
    readonly Dictionary<int, string> mecaniquesConfig = new(), capacitesConfig = new();
    readonly StringBuilder arbres = new();
    /// <summary>Our monsters (60001+): their row of « Donjon Wakfu.docx » (wiki\doc-wakfu.tsv), shown in the review files.</summary>
    readonly Dictionary<int, string> docWakfu = new();

    public int ExecuterWiki()
    {
        var chrono = System.Diagnostics.Stopwatch.StartNew();
        string db = Path.Combine(o.Jondo, "bases", "world.db");
        string content = Path.Combine(o.Client, "Dofus_Data", "StreamingAssets", "Content");
        string frBin = Path.Combine(content, "I18n", "fr.bin");
        string dossierWiki = Path.Combine(o.Sortie, "outils", "WawaSync", "wiki");
        string salles = o.Salles ?? Path.Combine(dossierWiki, "salles-monstres.tsv");
        string config = Path.Combine(dossierWiki, "donjons.json");
        string wikiJson = Path.Combine(o.Sortie, "data", "wiki.json");
        string bundlePictos = Path.Combine(content, "Picto", "Monsters", "monster_assets_2x.bundle");
        foreach (var f in new[] { db, frBin, salles, config, wikiJson, bundlePictos })
            if (!File.Exists(f)) throw new FileNotFoundException("Fichier source introuvable : " + f);

        Ligne("");
        Ligne($"WawaSync - wiki des donjons Jondo -> WawaBuilder ({DateTime.Now:yyyy-MM-dd HH:mm}){(o.Essai ? " [essai : rien n'est écrit]" : "")}");
        try
        {
            Charger(db, content, frBin);
            string doc = Path.Combine(dossierWiki, "doc-wakfu.tsv");
            if (File.Exists(doc))
                foreach (var l in File.ReadAllLines(doc))
                    if (l.Split('\t', 2) is [var i, var t] && int.TryParse(i, out var id)) docWakfu[id] = t;
            ChargerSortsAutomatiques(Path.Combine(o.Jondo, "datos", "nos_ajouts_sorts_automatiques.json"));
            ChargerMonstres();
            ChargerRaces(content);
            var jondo = LireSalles(salles);
            // the survey's boss column (Jondo's own code on today's files) wins: the Dungeons table of world.db is only
            // rewritten when the server starts, so it can still hold the bosses of before a change (2026-12-09: Nowel 37/38,
            // whose bosses Jondo had swapped, put back in datos\dungeons.json; the table, from the last start, still had them
            // swapped, and both bosses showed on both pages). It only fills a dungeon the survey gave no boss.
            Requete("SELECT Id, Bosses FROM Dungeons", r =>
            {
                if (!jondo.TryGetValue(r.GetInt32(0), out var d) || r.IsDBNull(1) || d.Boss.Count > 0) return;
                foreach (Match m in Regex.Matches(r.GetString(1), @"\d+"))
                    if (int.TryParse(m.Value, out var b) && b > 0 && !d.Boss.Contains(b)) d.Boss.Add(b);
            });
            Ligne($"Monstres : {monstres.Count} ; donjons de Jondo avec des salles : {jondo.Count}");

            var cfg = JsonNode.Parse(File.ReadAllText(config))!.AsObject();
            // the mechanics written from the review files (wikimecaniques.json), then donjons.json on top (later hand fixes)
            string fichierMecas = Path.Combine(dossierWiki, "mecaniques.json");
            var mecas = File.Exists(fichierMecas) ? JsonNode.Parse(File.ReadAllText(fichierMecas))!.AsObject() : new JsonObject();
            LireTextesConfig(mecas);
            LireTextesConfig(cfg);
            var textesPages = new Dictionary<string, Dictionary<string, string>>();
            foreach (var source in new[] { mecas["pages"] as JsonObject, cfg["pages"] as JsonObject })
                foreach (var (cle, v) in source ?? new JsonObject())
                {
                    if (v is not JsonObject champs) continue;
                    if (!textesPages.TryGetValue(cle, out var t)) textesPages[cle] = t = new();
                    foreach (var (champ, valeur) in champs) if (valeur is JsonValue) t[champ] = valeur.GetValue<string>();
                }
            var wiki = JsonNode.Parse(File.ReadAllText(wikiJson))!.AsObject();
            var liste = wiki["dungeons"]!.AsArray();

            // ---------- the pages ----------
            // pages added by an earlier run (« nouveau »: true) are rebuilt from the config: a renamed or removed
            // dungeon leaves no stale page behind
            foreach (var vieux in liste.Where(n => n?["nouveau"] is JsonNode x && x.GetValueKind() == JsonValueKind.True).ToList())
                liste.Remove(vieux);
            var pages = new List<(JsonObject entree, Page page)>();
            int introuvables = 0;
            foreach (var n in liste)
            {
                var e = n!.AsObject();
                var p = PageOfficielle(e, jondo, cfg);
                if (p == null) introuvables++;
                pages.Add((e, p));
            }
            int nouveaux = 0;
            foreach (var n in cfg["nouveaux"]?.AsArray() ?? new JsonArray())
            {
                var c = n!.AsObject();
                var p = PageNouvelle(c, jondo);
                if (p == null) continue;
                var e = new JsonObject
                {
                    ["name"] = p.Nom,
                    ["level"] = p.Niveau,
                    ["monsterId"] = p.Boss.FirstOrDefault(),
                    ["nouveau"] = true,   // written by WawaSync --wiki from donjons.json « nouveaux » (rebuilt each run)
                };
                if (c["slug"] is JsonNode s) e["slug"] = s.GetValue<string>();
                e["normal"] = "";
                e["succes"] = c["succes"]?.GetValue<string>() ?? "";
                // an entry of the same name already in wiki.json (a previous run) is replaced, not doubled
                var ancien = pages.FindIndex(x => (string)x.entree["name"] == p.Nom && (string)x.entree["slug"] == (string)e["slug"]);
                if (ancien >= 0) { pages[ancien] = (pages[ancien].entree, p); continue; }
                pages.Add((e, p));
                nouveaux++;
            }

            // ---------- the Stasis bracket of each page (the 8 columns of the wiki's Donjon page) ----------
            var tranches = LireTranches(Path.Combine(o.NosAjouts, "donnees", "stasis.json"));
            foreach (var (e, p) in pages)
            {
                // the level of the dungeon in the game when it has one: some 2.73 pages are 10 levels off (Grozilla et Grasmera)
                int niveau = p?.Jondo is int dj && jondo.TryGetValue(dj, out var enJeu) && enJeu.Niveau > 0 ? enJeu.Niveau : (int)e["level"];
                int t = tranches.De(p, (int)e["monsterId"], niveau);
                if (e["tranche"] is JsonNode v && v.GetValue<int>() == t) continue;
                e.Remove("tranche");
                e.Insert(e.IndexOf("level") + 1, "tranche", t);
            }
            Ligne("Tranches Stasis : " + string.Join(", ", pages.GroupBy(x => (int)x.entree["tranche"]).OrderBy(g => g.Key).Select(g => $"{g.Key} = {g.Count()}")));

            // the dungeons that are one big boss alone (« special »: a large card on the Donjon page)
            foreach (var (e, p) in pages)
            {
                string special = p == null ? null : p.Etiquette == "Titan" ? "titan"
                    : p.Familles?.Contains("Gardiens solitaires") == true || p.Boss.Any(b => monstres.TryGetValue(b, out var mb) && mb.Race == RaceGardiensSolitaires) ? "super-boss" : null;
                if ((string)e["special"] == special) continue;
                e.Remove("special");
                if (special != null) e.Insert(e.IndexOf("tranche") + 1, "special", special);
            }
            Ligne("Super boss et titans : " + string.Join(", ", pages.Where(x => x.entree["special"] != null).Select(x => $"{(string)x.entree["name"]} ({(string)x.entree["special"]})")));

            // ---------- texts ----------
            var cites = new SortedSet<int>();
            var anciens = new Dictionary<JsonObject, string>();
            foreach (var (e, p) in pages)
            {
                if (p == null) continue;
                // page-level texts: « pages » : { "<slug or name>": { generalites, mecaniqueFamille, complement } }
                if (textesPages.TryGetValue((string)e["slug"] ?? p.Nom, out var pg))
                {
                    if (pg.TryGetValue("generalites", out var ge)) p.Generalites = ge;
                    if (pg.TryGetValue("mecaniqueFamille", out var mf)) p.MecaniqueFamille = mf;
                    if (pg.TryGetValue("complement", out var co)) p.Complement = co;
                }
                anciens[e] = (string)e["normal"] ?? "";
                e["normal"] = Texte(p);
                foreach (var m in p.Boss.Concat(p.Monstres)) cites.Add(m);
            }
            if (o.Relecture != null) EcrirePaquets(pages, anciens, o.Relecture, jondo);
            Ligne($"Pages : {pages.Count} ({pages.Count - nouveaux} déjà dans wiki.json dont {introuvables} gardées telles quelles, {nouveaux} nouvelles)");
            if (sansTexte.Count > 0)
                Ligne($"  {sansTexte.Count} monstre(s) ont un comportement mais pas de texte de mécanique dans la config : {string.Join(", ", sansTexte)}");

            // ---------- report ----------
            Detail("");
            Detail("Pages (texte « normal ») :");
            foreach (var (e, p) in pages)
            {
                if (p == null) continue;
                Detail($"=== {p.Nom} (niv. {p.Niveau}{(p.Jondo is int j ? $", Jondo {j}" : "")})");
                Detail((string)e["normal"]);
            }
            Detail("");
            Detail("Comportements (sort de début de combat de chaque monstre cité) :");
            rap.Append(arbres);

            if (!o.Essai)
            {
                // the dungeons in level order (inside the wiki's columns, one per Stasis bracket), the new ones after the old ones of the same level
                var ordre = pages.Select((x, i) => (x.entree, i, niveau: (int)x.entree["level"])).OrderBy(x => x.niveau).ThenBy(x => x.i).Select(x => x.entree).ToList();
                liste.Clear();
                foreach (var e in ordre) { e.Parent?.AsArray().Remove(e); liste.Add(e); }
                var json = new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
                EcrireSiChange(wikiJson, Encoding.UTF8.GetBytes(wiki.ToJsonString(json) + "\n"));
                if (o.Icones) IconesMonstres(cites, wiki, bundlePictos, Path.Combine(o.Sortie, "icons", "monsters"));
            }
            else if (o.Icones && o.Relecture == null)   // dry run: the pictures go to the report folder, to look at them
                IconesMonstres(cites, wiki, bundlePictos, Path.Combine(o.Sortie, "outils", "WawaSync", "rapport", "icones-essai"));
        }
        finally { cx?.Dispose(); }

        Ligne($"Wiki terminé en {chrono.Elapsed.TotalSeconds:F1} s.");
        string dossierRapport = Path.Combine(o.Sortie, "outils", "WawaSync", "rapport");
        Directory.CreateDirectory(dossierRapport);
        File.WriteAllText(Path.Combine(dossierRapport, "derniere-synchro-wiki.txt"), rap.ToString(), new UTF8Encoding(false));
        Console.WriteLine($"Rapport du wiki : {Path.Combine(dossierRapport, "derniere-synchro-wiki.txt")}");
        return 0;
    }

    // ---------- data ----------

    void ChargerMonstres()
    {
        Requete("SELECT Id, json_extract(Data,'$.race'), json_extract(Data,'$.gfxId'), json_extract(Data,'$.spells.Array'), " +
                "json_extract(Data,'$.spellGrades.Array'), json_extract(Data,'$.grades.Array') FROM MonsterTemplates", r =>
        {
            var m = new Monstre { Id = r.GetInt32(0), Race = Int(r, 1), Gfx = Int(r, 2) };
            var sorts = new List<int>();
            var gradesSorts = new List<string>();
            if (!r.IsDBNull(3))
                using (var d = JsonDocument.Parse(r.GetString(3)))
                    foreach (var x in d.RootElement.EnumerateArray()) if (x.TryGetInt32(out var v)) sorts.Add(v);
            if (!r.IsDBNull(4))
                using (var d = JsonDocument.Parse(r.GetString(4)))
                    foreach (var x in d.RootElement.EnumerateArray()) gradesSorts.Add(x.ValueKind == JsonValueKind.String ? x.GetString() : "");
            // the top grade Jondo hands out (index), its level, and its behaviour, else that of the highest lower grade
            // that has one (lower grades spawn too)
            int haut = 0;
            if (!r.IsDBNull(5))
                using (var d = JsonDocument.Parse(r.GetString(5)))
                {
                    var gs = d.RootElement.EnumerateArray().ToList();
                    haut = Math.Max(0, Math.Min(gs.Count, GradesJondo) - 1);
                    for (int k = Math.Min(haut, gs.Count - 1); k >= 0 && m.Comportement == 0; k--) m.Comportement = IntJ(gs[k], "startingSpellId");
                    if (gs.Count > 0) m.Niveau = IntJ(gs[Math.Min(haut, gs.Count - 1)], "level");
                }
            for (int i = 0; i < sorts.Count; i++)
            {
                // "grade,level;grade,level;..." one per monster grade, read as Jondo reads it (DatabaseManager:
                // perGrade[Clamp(gradeIndex, 0, n - 1)]; 0 = the spell is absent at that grade and never cast,
                // SpellsAbsentAtGrade; no entry = grade 1). Every spell the monster casts at one of the grades Jondo hands
                // out (1-5: grade 6+ never spawns), at the highest of them: the Scarafeuille Immature summons at grades
                // 1-4 only, the Aberration spells of grade 6 are never cast.
                if (sorts[i] <= 0) continue;
                var entrees = i < gradesSorts.Count ? gradesSorts[i]?.Split(';', StringSplitOptions.RemoveEmptyEntries) : null;
                int g = 1;
                if (entrees is { Length: > 0 })
                {
                    g = 0;
                    for (int k = haut; k >= 0 && g <= 0; k--)
                        if (!int.TryParse(entrees[Math.Min(k, entrees.Length - 1)].Split(',')[0], out g)) g = 1;
                    if (g <= 0) continue;
                }
                m.Liste.Add((sorts[i], g));
            }
            monstres[m.Id] = m;
        });
    }

    /// <summary>Monster family names (MonsterRaceData.nameId): the table the mod serves (ours 9xx), else the client's.</summary>
    void ChargerRaces(string content)
    {
        foreach (var bundle in new[] { Path.Combine(o.Ajouts ?? "", "donnees", "MonsterRacesDataRoot.bundle"),
                                       Path.Combine(content, "Data", "data_assets_monsterracesdataroot.asset.bundle") })
        {
            if (!File.Exists(bundle)) continue;
            try
            {
                foreach (var kv in Client.LireDataRoot(bundle, "MonsterRaceData", "nameId"))
                    if (kv.Value.TryGetValue("nameId", out var n) && !nomsRaces.ContainsKey(kv.Key)) nomsRaces[kv.Key] = n;
            }
            catch (Exception ex) { Ligne($"  familles illisibles dans {bundle} : {ex.Message}"); }
        }
    }

    Dictionary<int, DonjonJondo> LireSalles(string tsv)
    {
        var res = new Dictionary<int, DonjonJondo>();
        foreach (var l in File.ReadLines(tsv).Skip(1))
        {
            var c = l.Split('\t');
            if (c.Length < 13 || !int.TryParse(c[0], out var id) || id <= 0) continue;
            if (!res.TryGetValue(id, out var d))
            {
                res[id] = d = new DonjonJondo { Id = id, Nom = c[1] };
                int.TryParse(c[2], out d.Niveau);
                foreach (Match m in Regex.Matches(c[3], @"\d+")) if (int.TryParse(m.Value, out var b) && b > 0) d.Boss.Add(b);
            }
            var s = new Salle { Boss = c[6] == "1" };
            int.TryParse(c[4], out s.Index);
            foreach (var groupe in c[12].Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                int deux = groupe.IndexOf(':');
                var g = new List<int>();
                s.Groupes.Add(g);
                foreach (var x in (deux >= 0 ? groupe[(deux + 1)..] : groupe).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                    if (int.TryParse(x, out var mid) && mid > 0) { s.Monstres.Add(mid); g.Add(mid); }
            }
            d.Salles.Add(s);
        }
        return res;
    }

    (int sort, int grade) NiveauDeSort(int niveauId)
    {
        if (niveauId <= 0) return (0, 0);
        if (niveauxDeSort.TryGetValue(niveauId, out var v)) return v;
        using (var cmd = cx.CreateCommand())
        {
            cmd.CommandText = "SELECT SpellId, Grade FROM SpellLevels WHERE Id=$i";
            cmd.Parameters.AddWithValue("$i", niveauId);
            using var r = cmd.ExecuteReader();
            v = r.Read() ? (Int(r, 0), Int(r, 1)) : (0, 0);
        }
        niveauxDeSort[niveauId] = v;
        return v;
    }

    /// <summary>The grade of a spell a monster uses (0 = its last grade), or the closest one it has.</summary>
    Grade GradeDe(int sortId, int grade)
    {
        var gs = Grades(sortId);
        if (gs.Count == 0) return null;
        if (grade <= 0) return gs[^1];
        return gs.FirstOrDefault(x => x.Numero == grade) ?? gs.LastOrDefault(x => x.Numero < grade) ?? gs[0];
    }

    void LireTextesConfig(JsonObject cfg)
    {
        if (cfg["monstres"] is JsonObject ms)
            foreach (var kv in ms)
            {
                if (!int.TryParse(kv.Key, out var id) || kv.Value is not JsonObject v) continue;
                if (v["mecanique"] is JsonNode me) mecaniquesConfig[id] = me.GetValue<string>();
                if (v["capacites"] is JsonNode ca) capacitesConfig[id] = ca.GetValue<string>();
            }
    }

    static List<int> Entiers(JsonNode n) =>
        n is JsonArray a ? a.Where(x => x != null).Select(x => x.GetValue<int>()).ToList() : null;

    // ---------- Stasis brackets ----------

    /// <summary>The brackets of Nos ajouts\donnees\stasis.json, read with the server's rule (Stasis.cs, TrancheDe): the
    /// bracket written for the dungeon, else the one of its boss (tranchesParBoss), else the one just above its level.</summary>
    sealed class Tranches
    {
        public List<int> Niveaux = new();
        public Dictionary<int, int> ParDonjon = new(), ParBoss = new();
        public int De(Page p, int boss, int niveau)
        {
            var ids = new List<int>();
            if (p?.Fiche is int f) ids.Add(f);
            if (p != null) ids.AddRange(p.JondoIds);
            foreach (var id in ids) if (ParDonjon.TryGetValue(id, out var t)) return t;
            foreach (var b in new[] { boss }.Concat(p?.Boss ?? new())) if (ParBoss.TryGetValue(b, out var t)) return t;
            return Niveaux.FirstOrDefault(n => niveau <= n, Niveaux[^1]);
        }
    }

    /// <summary>Official monster family « Gardiens solitaires » (bosses fought alone).</summary>
    const int RaceGardiensSolitaires = 277;

    static Tranches LireTranches(string chemin)
    {
        var j = JsonNode.Parse(File.ReadAllText(chemin))!.AsObject();
        var t = new Tranches { Niveaux = Entiers(j["niveaux"]) };
        foreach (var (niveau, donjons) in j["tranches"]!.AsObject())
            foreach (var d in donjons!.AsArray()) t.ParDonjon.TryAdd(d!["id"]!.GetValue<int>(), int.Parse(niveau));
        foreach (var (boss, niveau) in j["tranchesParBoss"] as JsonObject ?? new()) t.ParBoss[int.Parse(boss)] = niveau!.GetValue<int>();
        return t;
    }

    // ---------- pages ----------

    Page PageOfficielle(JsonObject e, Dictionary<int, DonjonJondo> jondo, JsonObject cfg)
    {
        string nom = (string)e["name"], slug = (string)e["slug"];
        int niveau = (int)e["level"], boss = (int)e["monsterId"];
        var reglage = (cfg["officiels"] as JsonObject)?[slug ?? nom] as JsonObject;
        if (reglage?["garder"] is JsonNode g && g.GetValue<bool>()) return null;   // hand-written page kept
        var ids = reglage?["jondo"] switch
        {
            JsonArray a => a.Select(x => x!.GetValue<int>()).ToList(),
            JsonNode n => new List<int> { n.GetValue<int>() },
            _ => new List<int>(),
        };
        if (ids.Count == 0)
        {
            var cands = jondo.Values.Where(d => d.Boss.Contains(boss)).ToList();
            if (cands.Count > 1) cands = cands.OrderBy(d => Math.Abs(d.Niveau - niveau)).ToList();
            if (cands.Count > 0) ids.Add(cands[0].Id);
        }
        var djs = ids.Where(jondo.ContainsKey).Select(i => jondo[i]).ToList();
        var p = new Page { Nom = nom, Niveau = niveau, Jondo = djs.FirstOrDefault()?.Id, Groupe = reglage?["groupe"]?.GetValue<string>(), Generalites = reglage?["generalites"]?.GetValue<string>() };
        p.JondoIds = djs.Select(d => d.Id).ToList();
        var bossCfg = Entiers(reglage?["boss"]);
        List<int> dansLesSalles;
        if (djs.Count == 0)
        {
            // no room of Jondo holds it: the monsters the 2.73 page showed (its pictures), and for the bosses the
            // pictures of EVERY boss heading (Grozilla et Grasmera had one section per boss)
            string ancien = (string)e["normal"] ?? "";
            int coupe = ancien.IndexOf("Boss :", StringComparison.Ordinal);
            var avant = coupe >= 0 ? ancien[..coupe] : ancien;
            var tetes = string.Join("\n", ancien.Split('\n').Where(x => x.StartsWith("## ") && x.Contains("Boss :")));
            dansLesSalles = Regex.Matches(avant, @"icons/monsters/(\d+)\.png").Select(m => int.Parse(m.Groups[1].Value)).Distinct().ToList();
            bossCfg ??= Regex.Matches(tetes, @"icons/monsters/(\d+)\.png").Select(m => int.Parse(m.Groups[1].Value)).Distinct()
                .OrderByDescending(b => monstres.TryGetValue(b, out var mb) ? mb.Niveau : 0).ToList();
            Ligne($"  « {nom} » ({niveau}) : aucune salle dans Jondo, monstres repris de la page 2.73 ({dansLesSalles.Count} monstres, boss {string.Join(", ", bossCfg)})");
        }
        else dansLesSalles = djs.SelectMany(d => d.Salles).SelectMany(s => s.Monstres).Distinct().ToList();
        if (bossCfg != null && bossCfg.Count > 0) p.Boss = bossCfg;
        else
        {
            p.Boss = djs.SelectMany(d => d.Boss).Distinct().Where(b => monstres.ContainsKey(b)).ToList();
            if (!p.Boss.Contains(boss) && monstres.ContainsKey(boss)) p.Boss.Insert(0, boss);
            p.Boss = p.Boss.OrderByDescending(b => monstres[b].Niveau).ToList();
        }
        foreach (var b in Entiers(reglage?["bossEnPlus"]) ?? new()) if (!p.Boss.Contains(b)) p.Boss.Add(b);
        var sans = Entiers(reglage?["sansMonstres"]) ?? new();
        p.Monstres = dansLesSalles.Where(m => !p.Boss.Contains(m) && !sans.Contains(m)).ToList();
        foreach (var m in Entiers(reglage?["monstresEnPlus"]) ?? new()) if (!p.Monstres.Contains(m)) p.Monstres.Add(m);
        foreach (var m in p.Boss.Concat(p.Monstres).Where(m => !monstres.ContainsKey(m)))
            Ligne($"  ATTENTION « {nom} » : monstre {m} absent de MonsterTemplates");
        return p;
    }

    Page PageNouvelle(JsonObject c, Dictionary<int, DonjonJondo> jondo)
    {
        // « nosAjouts »: id of our dungeon sheet (Nos ajouts\donnees\donjons\<id> <nom>.json, what Installer.ps1 puts
        // in the game): its name, level, boss and room monsters; the config's own fields win when present
        JsonObject fiche = null;
        if (c["nosAjouts"] is JsonNode na)
        {
            int idFiche = na.GetValue<int>();
            string dossier = Path.Combine(o.NosAjouts, "donnees", "donjons");
            // a dungeon that lost its place for a while keeps its sheet in donnees\en-attente\donjons (the five that stood in La
            // Source until 2026-12-28): its page stays
            string attente = Path.Combine(o.NosAjouts, "donnees", "en-attente", "donjons");
            string chemin = new[] { dossier, attente }.Where(Directory.Exists).SelectMany(d => Directory.GetFiles(d, $"{idFiche} *.json")).FirstOrDefault();
            if (chemin == null) { Ligne($"  ATTENTION donjon de nos ajouts {idFiche} : fiche introuvable dans {dossier}, page non écrite"); return null; }
            fiche = JsonNode.Parse(File.ReadAllText(chemin))!.AsObject();
        }
        var p = new Page
        {
            Fiche = c["nosAjouts"]?.GetValue<int>(),
            Nom = c["name"]?.GetValue<string>() ?? (string)fiche?["nom"],
            Niveau = c["level"]?.GetValue<int>() ?? (int?)fiche?["niveau"] ?? 0,
            Groupe = c["groupe"]?.GetValue<string>(),
            Generalites = c["generalites"]?.GetValue<string>(),
            Etiquette = c["titre"]?.GetValue<string>() ?? "Boss",
        };
        if (p.Nom == null) { Ligne("  ATTENTION une entrée de « nouveaux » n'a ni name ni nosAjouts : ignorée"); return null; }
        if (c["famille"] is JsonNode f) p.Familles = f is JsonArray fa ? fa.Select(x => x!.GetValue<string>()).ToList() : new List<string> { f.GetValue<string>() };
        int? id = c["jondo"]?.GetValue<int>();
        if (id is int j)
        {
            if (!jondo.TryGetValue(j, out var dj)) { Ligne($"  ATTENTION « {p.Nom} » : donjon Jondo {j} absent des salles, page non écrite"); return null; }
            p.Jondo = j;
            p.JondoIds.Add(j);
            p.Boss = Entiers(c["boss"]) ?? dj.Boss.Where(b => monstres.ContainsKey(b)).OrderByDescending(b => monstres[b].Niveau).ToList();
            p.Monstres = dj.Salles.SelectMany(s => s.Monstres).Distinct().Where(m => !p.Boss.Contains(m)).ToList();
        }
        else
        {
            p.Boss = Entiers(c["boss"]) ?? Entiers(fiche?["boss"]) ?? new();
            p.Monstres = Entiers(c["monstres"]) ?? Entiers(fiche?["monstres"]) ?? new();
        }
        foreach (var m in p.Boss.Concat(p.Monstres).Where(m => !monstres.ContainsKey(m)))
            Ligne($"  ATTENTION « {p.Nom} » : monstre {m} absent de MonsterTemplates");
        return p;
    }

    // ---------- the page text (2.73 layout) ----------

    string Texte(Page p)
    {
        var l = new List<string>();
        int section = 0;
        var monstresTries = p.Monstres.Where(monstres.ContainsKey).OrderBy(m => NomMonstre(m), StringComparer.Create(CultureInfo.GetCultureInfo("fr-FR"), true)).ToList();
        if (monstresTries.Count > 0)
        {
            section++;
            var familles = p.Familles ?? monstresTries.GroupBy(m => monstres[m].Race).OrderByDescending(x => x.Count())
                .Select(x => NomRace(x.Key)).Where(x => x != null).Distinct().ToList();
            if (familles.Count <= 1) l.Add($"## I. Famille de monstre : {{c:blue|{familles.FirstOrDefault() ?? "Monstres"}}}");
            else l.Add($"## I. Familles de monstres : {string.Join(", ", familles.Select(x => $"{{c:blue|{x}}}"))}");
            var mecas = monstresTries.ToDictionary(m => m, Mecanique);
            string commune = mecas.Values.Distinct().Count() == 1 && monstresTries.Count > 1 ? mecas.Values.First() : null;
            if (p.MecaniqueFamille != null) l.Add("Mécanique de la famille de monstre : " + p.MecaniqueFamille);
            else if (!string.IsNullOrEmpty(commune)) l.Add("Mécanique de la famille de monstre : " + commune);
            foreach (var m in monstresTries)
            {
                l.Add($"{Icone(m, 34)}{NomMonstre(m)} : {Capacites(m)}");
                if (commune == null && !string.IsNullOrEmpty(mecas[m]))
                {
                    // the site indents only « >> » lines: every line of a monster's mechanic keeps it (« - » bullets too)
                    var lignes = mecas[m].Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                    l.Add(">> Mécanique : " + lignes[0]);
                    foreach (var x in lignes.Skip(1)) l.Add(">> " + x);
                }
            }
        }
        section++;
        string chiffre = section == 1 ? "I" : "II";
        var boss = p.Boss.Where(monstres.ContainsKey).ToList();
        if (boss.Count == 0) return string.Join("\n", l);
        if (p.Groupe != null || boss.Count == 1)
        {
            string titre = p.Groupe ?? NomMonstre(boss[0]);
            l.Add($"## {chiffre}. {p.Etiquette} : {{c:green|{titre}}} {string.Concat(boss.Select(b => Icone(b, 40)))}");
            if (p.Generalites != null) l.Add("Généralités : " + p.Generalites);
            l.Add("Présentation : " + CapacitesDe(boss));
            // a group of bosses (Blops Royaux, Gelées Royales, Tynrils): one shared text, or one line per boss that has one
            var avec = boss.Select(b => (b, me: Mecanique(b))).Where(x => !string.IsNullOrEmpty(x.me)).ToList();
            var distinctes = avec.Select(x => x.me).Distinct().ToList();
            if (distinctes.Count <= 1) l.Add("Mécanique :" + Suite(distinctes.Count == 0 ? "aucune" : distinctes[0]));
            else l.Add("Mécanique :\n" + string.Join("\n", avec.Select(x => $"- {NomMonstre(x.b)} : {x.me}")));
        }
        else
        {
            l.Add($"## {chiffre}. {p.Etiquette} : {string.Join("   ", boss.Select(b => $"{{c:green|{NomMonstre(b)}}} {Icone(b, 40)}"))}");
            if (p.Generalites != null) l.Add("Généralités : " + p.Generalites);
            foreach (var b in boss)
            {
                string court = NomCourt(b, boss);
                l.Add($"Présentation {court} : {Capacites(b)}");
                var me = Mecanique(b);
                l.Add($"Mécanique {court} :" + Suite(string.IsNullOrEmpty(me) ? "aucune" : me));
            }
        }
        if (!string.IsNullOrWhiteSpace(p.Complement)) l.Add(p.Complement.Trim());
        return string.Join("\n", l);
    }

    // a mechanic written as a bullet list starts on the next line (« Mécanique : » then « - ... », like the 2.73 pages)
    static string Suite(string me) => me.StartsWith("- ", StringComparison.Ordinal) ? "\n" + me : " " + me;

    string Icone(int m, int h) => $"{{icon:icons/monsters/{m}.png|{NomMonstre(m)}|{h}}}";

    /// <summary>« Fuji Givrefoux Nourricière » -> « Fuji » when no other boss of the room starts the same way
    /// (« Minibulia, Dragon Poché » -> « Minibulia » : the comma is not part of it).</summary>
    string NomCourt(int b, List<int> boss)
    {
        static string Premier(string n) => n.Split(' ')[0].TrimEnd(',', ';', ':');
        string nom = NomMonstre(b), premier = Premier(nom);
        return boss.Count(x => Premier(NomMonstre(x)) == premier) == 1 ? premier : nom;
    }

    string NomRace(int race) => nomsRaces.TryGetValue(race, out var n) && textes.Get(n) is string s && s.Length > 0 ? s : null;

    string CapacitesDe(List<int> ms)
    {
        if (ms.Count == 1) return Capacites(ms[0]);
        var p = new Profil();
        foreach (var m in ms) Analyser(m, p);
        return p.Texte();
    }

    string Capacites(int m)
    {
        if (capacitesConfig.TryGetValue(m, out var c)) return c;
        var p = new Profil();
        Analyser(m, p);
        return p.Texte();
    }

    // ---------- capacities ----------

    sealed class Profil
    {
        public bool Melee, Distance;
        public readonly HashSet<string> Tags = new();
        public readonly HashSet<string> Boosts = new(), Malus = new();
        public bool RetPa, RetPm, RetPo;

        static readonly string[] Ordre =
        {
            "Poison", "OS", "Soin", "Résurrection", "#boost", "Protection", "Renvoi de dommages", "Invulnérable", "Invisible",
            "Invocation", "Double", "Illusions", "Piège", "Glyphe", "Rune", "Poussée", "Attirance", "Approche", "Téléportation",
            "TP symétrique", "Échange de position", "#ret", "#malus", "Vulné", "Érosion", "Debuff", "Insoignable", "Affaibli",
            "Pesanteur", "Pacifiste", "Passe-tour", "Indéplaçable", "Partage de dégâts", "Interception de dommages", "Renvoi de sort",
        };

        static readonly string[] OrdreCategories = { "PA", "PM", "PO", "Dégâts", "Vitalité", "Critique", "Tacle", "Fuite", "Esquive", "Soin", "Retrait", "Stats" };

        static string AvecCategories(string mot, HashSet<string> cats)
        {
            var c = OrdreCategories.Where(cats.Contains).ToList();
            var sansStats = c.Where(x => x != "Stats").ToList();
            if (sansStats.Count == 0) return mot;
            if (sansStats.Count <= 2 && sansStats.Count == c.Count) return mot + " " + string.Join(" / ", sansStats);
            return mot;
        }

        public string Texte()
        {
            var res = new List<string>();
            if (Melee && Distance) res.Add("Dégâts distance / mêlée");
            else if (Melee) res.Add("Dégâts mêlée");
            else if (Distance) res.Add("Dégâts distance");
            foreach (var t in Ordre)
            {
                if (t == "#boost") { if (Boosts.Count > 0) res.Add(AvecCategories("Boost", Boosts)); continue; }
                if (t == "#malus") { if (Malus.Count > 0) res.Add(AvecCategories("Malus", Malus)); continue; }
                if (t == "#ret")
                {
                    if (RetPa && RetPm) res.Add("RET PA/PM"); else if (RetPa) res.Add("RET PA"); else if (RetPm) res.Add("RET PM");
                    if (RetPo) res.Add("RET PO");
                    continue;
                }
                if (Tags.Contains(t)) res.Add(t);
            }
            foreach (var t in Tags.Where(x => !Ordre.Contains(x)).OrderBy(x => x)) res.Add(t);
            return res.Count == 0 ? "Aucune attaque" : string.Join(" + ", res);
        }
    }

    static readonly HashSet<int> Degats = new()
    {
        91, 92, 93, 94, 95, 96, 97, 98, 99, 100, 144, 2822, 2828, 85, 86, 87, 88, 89, 1067, 1068, 1069, 1070, 1071, 275, 276, 277, 278, 279,
        1092, 1093, 1094, 1095, 1096, 672, 1012, 1013, 1014, 1015, 1016, 1123, 1124, 1125, 1126, 1127, 1048, 82,
    };
    static readonly HashSet<int> DegatsParPaPm = new() { 1131, 1132, 1133, 1134, 1135, 1136, 1137, 1138 };
    static readonly HashSet<int> Soins = new() { 108, 81, 143, 1109, 786, 2973, 90, 2998, 2999, 3000, 3001, 3002 };
    static readonly HashSet<int> Invocations = new() { 181, 1008, 405, 2796, 185, 621, 1011, 1189 };
    static readonly Dictionary<int, string> Boosts = new()
    {
        [111] = "PA", [128] = "PM", [117] = "PO", [112] = "Dégâts", [138] = "Dégâts", [1171] = "Dégâts", [2800] = "Dégâts", [2812] = "Dégâts",
        [1054] = "Dégâts", [414] = "Dégâts", [418] = "Dégâts", [118] = "Stats", [119] = "Stats", [123] = "Stats", [126] = "Stats", [788] = "Stats",
        [125] = "Vitalité", [1078] = "Vitalité", [115] = "Critique", [753] = "Tacle", [752] = "Fuite", [160] = "Esquive", [161] = "Esquive",
        [178] = "Soin", [410] = "Retrait", [412] = "Retrait",
    };
    static readonly HashSet<int> Protections = new() { 210, 211, 212, 213, 214, 240, 241, 242, 243, 244, 1076, 416, 1020, 1039, 1040, 105, 265, 1044 };
    static readonly Dictionary<int, string> Malus = new()
    {
        [145] = "Dégâts", [186] = "Dégâts", [1172] = "Dégâts", [152] = "Stats", [154] = "Stats", [155] = "Stats", [157] = "Stats",
        [266] = "Stats", [267] = "Stats", [268] = "Stats", [269] = "Stats", [270] = "Stats", [271] = "Stats", [1033] = "Vitalité",
        [153] = "Vitalité", [171] = "Critique", [755] = "Tacle", [754] = "Fuite", [162] = "Esquive", [163] = "Esquive", [179] = "Soin",
        [411] = "Retrait", [413] = "Retrait",
    };
    static readonly HashSet<int> Vulnes = new() { 1077, 215, 216, 217, 218, 219, 417 };
    static readonly HashSet<int> RetraitsPa = new() { 1079, 168, 84, 440, 101 };
    static readonly HashSet<int> RetraitsPm = new() { 1080, 169, 77, 441, 127 };
    static readonly HashSet<int> RetraitsPo = new() { 116, 320 };

    void Analyser(int monstreId, Profil p)
    {
        if (!monstres.TryGetValue(monstreId, out var m)) return;
        foreach (var (sort, grade) in m.Liste)
        {
            var g = GradeDe(sort, grade);
            if (g == null) continue;
            Parcourir(p, g, EstMelee(g), 0, new HashSet<(int, int)> { (sort, g.Numero) }, false);
        }
    }

    /// <summary>A spell is a melee one when it is cast at 1 cell, or on the caster with a small zone around him.</summary>
    static bool EstMelee(Grade g)
    {
        if (g.PoMax >= 2) return false;
        if (g.PoMax == 1) return true;
        int zone = g.Effets.Where(e => Degats.Contains(e.EffectId)).Select(e => (char)e.Shape == 'P' ? 0 : e.P1).DefaultIfEmpty(0).Max();
        return zone <= 1;
    }

    void Parcourir(Profil p, Grade g, bool melee, int profondeur, HashSet<(int, int)> vus, bool dansPiege)
    {
        foreach (var e in g.Effets)
        {
            if ((e.Flags & 16) != 0) continue;   // the tooltip's copy of what a sub-spell does
            Classer(p, e, melee, dansPiege);
            bool piege = EffetsPiege.Contains(e.EffectId);
            if ((piege || EffetsLanceSort.Contains(e.EffectId)) && e.DiceNum > 0 && profondeur < 3)
            {
                var sub = GradeDe(e.DiceNum, Math.Max(1, e.DiceSide));
                if (sub != null && vus.Add((e.DiceNum, sub.Numero))) Parcourir(p, sub, melee, profondeur + 1, vus, dansPiege || piege);
            }
        }
    }

    /// <summary>Who a target mask names: enemies, allies (not the caster), the caster. Empty = everybody in the zone.</summary>
    static (bool ennemis, bool allies, bool soi) Cibles(string masque)
    {
        bool en = false, al = false, so = false, nomme = false;
        foreach (var t0 in (masque ?? "").Split(','))
        {
            var t = t0.Trim();
            if (t.Length == 0) continue;
            switch (t)
            {
                case "A": case "H": case "L": case "I": case "J": case "D": case "M": case "S": en = true; nomme = true; break;
                case "a": al = true; so = true; nomme = true; break;
                case "g": case "h": case "l": case "i": case "j": case "d": case "m": case "s": al = true; nomme = true; break;
                case "c": case "C": so = true; nomme = true; break;
            }
        }
        return nomme ? (en, al, so) : (true, true, true);
    }

    void Classer(Profil p, Brut e, bool melee, bool dansPiege)
    {
        var (en, al, so) = Cibles(e.Masque);
        string trig = e.Declencheurs ?? "";
        bool periodique = Regex.IsMatch(trig, @"(^|\|)T[BE]");
        int id = e.EffectId;
        if (Degats.Contains(id))
        {
            if (!en) return;
            if (periodique) p.Tags.Add("Poison");
            else if (!dansPiege) { if (melee) p.Melee = true; else p.Distance = true; }
            return;
        }
        if (DegatsParPaPm.Contains(id)) { if (en) p.Tags.Add("Poison"); return; }
        if (Soins.Contains(id)) { if (al || so) p.Tags.Add("Soin"); return; }
        if (Invocations.Contains(id)) { p.Tags.Add("Invocation"); return; }
        if (Boosts.TryGetValue(id, out var bc)) { if (al || so) p.Boosts.Add(bc); else if (en && id == 117) { } return; }
        if (Protections.Contains(id)) { if (al || so) p.Tags.Add("Protection"); return; }
        if (Malus.TryGetValue(id, out var mc)) { if (en) p.Malus.Add(mc); return; }
        if (Vulnes.Contains(id)) { if (en) p.Tags.Add("Vulné"); return; }
        if (RetraitsPa.Contains(id)) { if (en) p.RetPa = true; return; }
        if (RetraitsPm.Contains(id)) { if (en) p.RetPm = true; return; }
        if (RetraitsPo.Contains(id)) { if (en) p.RetPo = true; return; }
        switch (id)
        {
            case 1163:   // damage taken x n %
                if (e.DiceNum < 100 && (al || so)) p.Tags.Add("Protection");
                else if (e.DiceNum > 100 && en) p.Tags.Add("Vulné");
                return;
            case 1159:   // heals received x n %
                if (e.DiceNum < 100 && en) p.Malus.Add("Soin");
                return;
            case 780: p.Tags.Add("Résurrection"); return;
            case 150: if (al || so) p.Tags.Add("Invisible"); return;
            case 400: p.Tags.Add("Piège"); return;
            case 401: case 402: case 1091: case 1165: p.Tags.Add("Glyphe"); return;
            case 2022: p.Tags.Add("Rune"); return;
            case 5: case 1103: p.Tags.Add("Poussée"); return;
            case 6: p.Tags.Add("Attirance"); return;
            case 1042: p.Tags.Add("Approche"); return;
            case 4: case 1101: case 1099: case 1100: p.Tags.Add("Téléportation"); return;
            case 1104: case 1105: case 1106: p.Tags.Add("TP symétrique"); return;
            case 8: case 1023: p.Tags.Add("Échange de position"); return;
            case 180: p.Tags.Add("Double"); return;
            case 1097: p.Tags.Add("Illusions"); return;
            case 141: if (en) p.Tags.Add("OS"); return;
            case 140: if (en) p.Tags.Add("Passe-tour"); return;
            case 1061: p.Tags.Add("Partage de dégâts"); return;
            case 765: p.Tags.Add("Interception de dommages"); return;
            case 107: case 220: if (al || so) p.Tags.Add("Renvoi de dommages"); return;
            case 106: if (al || so) p.Tags.Add("Renvoi de sort"); return;
            case 776: if (en) p.Tags.Add("Érosion"); return;
            case 132: case 1075: if (en) p.Tags.Add("Debuff"); return;
            case 950:
                {
                    string nom = NomEtat(e.Value);
                    if (nom == null) return;
                    string n = SansAccents(nom).ToLowerInvariant();
                    if (en && n.Contains("insoignable")) p.Tags.Add("Insoignable");
                    else if (en && n.Contains("affaibli")) p.Tags.Add("Affaibli");
                    else if (en && n.Contains("pesanteur")) p.Tags.Add("Pesanteur");
                    else if (en && n.Contains("pacifiste")) p.Tags.Add("Pacifiste");
                    else if ((al || so) && n.Contains("invulnerable")) p.Tags.Add("Invulnérable");
                    else if ((al || so) && (n.Contains("indeplacable") || n.Contains("inebranlable") || n.Contains("enracine"))) p.Tags.Add("Indéplaçable");
                    else if ((al || so) && n.Contains("invisib")) p.Tags.Add("Invisible");
                    return;
                }
        }
    }

    string NomEtat(int etat) => nomsEtats.TryGetValue(etat, out var n) && textes.Get(n) is string s && s.Trim('{', '}', ' ').Length > 0 ? s.Trim('{', '}', ' ') : null;

    static string SansAccents(string s)
    {
        var d = s.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(d.Length);
        foreach (var ch in d) if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark) sb.Append(ch);
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }

    // ---------- mechanics ----------

    readonly Dictionary<int, string> mecaniques = new();
    readonly HashSet<int> arbresEcrits = new();

    /// <summary>
    /// A monster's mechanic: the text written for it in the config (« monstres »). Behaviour spells are programs (states,
    /// thresholds, chained spells): read row by row they make no sentence a player can use, so they are written by hand
    /// from the review files (--relecture) and the generator only reports the monsters that have one and no text.
    /// </summary>
    string Mecanique(int monstreId)
    {
        if (mecaniques.TryGetValue(monstreId, out var deja)) return deja;
        string res = mecaniquesConfig.TryGetValue(monstreId, out var t) && !string.IsNullOrWhiteSpace(t) ? t.Trim() : null;
        if (monstres.TryGetValue(monstreId, out var m) && m.Comportement > 0)
        {
            var (sort, grade) = NiveauDeSort(m.Comportement);
            if (sort > 0 && arbresEcrits.Add(monstreId))
            {
                arbres.AppendLine($"#{monstreId} {NomMonstre(monstreId)} : comportement {m.Comportement} = sort {sort} « {NomSort(sort)} » grade {grade}");
                Arbre(arbres, sort, grade, "  ", 0, new HashSet<(int, int)> { (sort, grade) });
                if (!mecaniquesConfig.ContainsKey(monstreId)) sansTexte.Add(monstreId);
            }
        }
        mecaniques[monstreId] = res;
        return res;
    }

    readonly SortedSet<int> sansTexte = new();

    void Arbre(StringBuilder sb, int sortId, int grade, string indent, int profondeur, HashSet<(int, int)> vus)
    {
        var g = GradeDe(sortId, grade);
        if (g == null) { sb.AppendLine(indent + $"(sort {sortId} grade {grade} introuvable)"); return; }
        foreach (var e in g.Effets)
        {
            string txt = e.EffectId == 950 || e.EffectId == 951 || e.EffectId == 952 ? $"{TexteEffet(e.EffectId)} = {NomEtat(e.Value) ?? "(sans nom)"} #{e.Value}" : (Phrase(e) ?? TexteEffet(e.EffectId));
            sb.AppendLine($"{indent}[{e.Declencheurs}|{e.Masque}|f{e.Flags}] {e.EffectId} {SansBalises(txt)} (d{e.DiceNum},{e.DiceSide} v{e.Value} t{e.Duration}{(e.Delai > 0 ? $" r{e.Delai}" : "")} z{(char)e.Shape}{e.P1})");
            if ((EffetsLanceSort.Contains(e.EffectId) || EffetsPiege.Contains(e.EffectId)) && e.DiceNum > 0)
            {
                var cle = (e.DiceNum, Math.Max(1, e.DiceSide));
                if (profondeur >= 4 || !vus.Add(cle)) { sb.AppendLine($"{indent}    -> sort {e.DiceNum} « {NomSort(e.DiceNum)} » g{cle.Item2} (déjà vu ou trop profond)"); continue; }
                sb.AppendLine($"{indent}    -> sort {e.DiceNum} « {NomSort(e.DiceNum)} » g{cle.Item2}");
                Arbre(sb, e.DiceNum, cle.Item2, indent + "      ", profondeur + 1, vus);
            }
        }
    }

    /// <summary>First draft: one sentence per trigger, the effects' client sentences with their targets.</summary>
    string DecrireComportement(int sort, int grade)
    {
        var clauses = new List<(string quand, string quoi)>();
        Decrire(clauses, sort, grade, null, 0, new HashSet<(int, int)> { (sort, grade) });
        if (clauses.Count == 0) return null;
        var groupes = new List<(string quand, List<string> quoi)>();
        foreach (var (quand, quoi) in clauses)
        {
            var gr = groupes.FirstOrDefault(x => x.quand == quand);
            if (gr.quoi == null) { gr = (quand, new List<string>()); groupes.Add(gr); }
            if (!gr.quoi.Contains(quoi)) gr.quoi.Add(quoi);
        }
        return string.Join(" ", groupes.Select(g => (g.quand == null ? "" : g.quand + " : ") + string.Join(", ", g.quoi) + "."));
    }

    void Decrire(List<(string, string)> res, int sortId, int grade, string quandParent, int profondeur, HashSet<(int, int)> vus)
    {
        var g = GradeDe(sortId, grade);
        if (g == null) return;
        foreach (var e in g.Effets)
        {
            if ((e.Flags & 16) != 0) continue;
            string cond = Condition(e.Declencheurs, e.Masque);
            string quand = quandParent == null ? cond : cond == null ? quandParent : quandParent + ", " + cond;
            if (EffetsLanceSort.Contains(e.EffectId) || EffetsPiege.Contains(e.EffectId))
            {
                if (EffetsPiege.Contains(e.EffectId)) res.Add((quand, e.EffectId == 400 ? "pose un piège" : "pose un glyphe"));
                var cle = (e.DiceNum, Math.Max(1, e.DiceSide));
                if (e.DiceNum > 0 && profondeur < 4 && vus.Add(cle)) Decrire(res, e.DiceNum, cle.Item2, quand, profondeur + 1, vus);
                continue;
            }
            var quoi = PhraseMeca(e);
            if (quoi != null) res.Add((quand, quoi));
        }
    }

    string PhraseMeca(Brut e)
    {
        var t = Phrase(e);
        if (string.IsNullOrEmpty(t)) return null;
        if (e.Duration < 0 && (e.EffectId == 950)) t += " (permanent)";
        return t + Sur(e.Masque);
    }

    static string Sur(string masque)
    {
        var (en, al, so) = Cibles(masque);
        if (en && al) return " sur tout le monde";
        if (en) return " sur ses ennemis";
        if (al && so) return " sur lui et ses alliés";
        if (al) return " sur ses alliés";
        if (so) return " sur lui-même";
        return "";
    }

    static string Condition(string trig, string masque)
    {
        if (string.IsNullOrEmpty(trig) || trig == "I") return null;
        var parts = trig.Split('|', StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()).ToList();
        var mots = parts.Select(x => x switch
        {
            "TB" => "au début du tour",
            "TE" => "à la fin du tour",
            "D" or "DBE" => "quand il subit des dommages",
            "DM" or "DCAC" => "quand il est frappé en mêlée",
            "DR" => "quand il est frappé à distance",
            "DS" => "quand il subit des dommages de sort",
            "DBA" => "quand un allié le frappe",
            "DE" => "quand il subit des dommages Terre",
            "DF" => "quand il subit des dommages Feu",
            "DW" => "quand il subit des dommages Eau",
            "DA" => "quand il subit des dommages Air",
            "DN" => "quand il subit des dommages Neutre",
            "X" => "à sa mort",
            _ => $"[{x}]",
        });
        var s = string.Join(" ou ", mots);
        return char.ToUpper(s[0]) + s[1..];
    }

    // ---------- review files (--relecture): what a person needs to write the mechanics by hand ----------

    void EcrirePaquets(List<(JsonObject entree, Page page)> pages, Dictionary<JsonObject, string> anciens, string dossier, Dictionary<int, DonjonJondo> jondo)
    {
        Directory.CreateDirectory(dossier);
        foreach (var f in Directory.GetFiles(dossier, "*.txt")) File.Delete(f);
        int n = 0;
        var index = new StringBuilder();
        var dejaDetailles = new Dictionary<int, string>();   // a monster in several pages: its sheet in the first one only
        foreach (var (e, p) in pages)
        {
            if (p == null) continue;
            n++;
            var sb = new StringBuilder();
            string cle = (string)e["slug"] ?? p.Nom;
            sb.AppendLine($"=== {p.Nom} (niveau {p.Niveau}) — clé de page : « {cle} »{(p.Jondo is int j ? $" — donjon Jondo {j}" : "")}");
            sb.AppendLine();
            sb.AppendLine("--- Ancien texte (wiki 2.73) :");
            sb.AppendLine(anciens.TryGetValue(e, out var a) && a.Length > 0 ? a : "(nouvelle page : pas d'ancien texte)");
            sb.AppendLine();
            sb.AppendLine("--- Nouveau texte calculé (familles et capacités depuis Jondo ; les mécaniques sont à écrire) :");
            sb.AppendLine((string)e["normal"]);
            sb.AppendLine();
            foreach (var dj in p.JondoIds.Where(jondo.ContainsKey).Select(i => jondo[i]))
            {
                sb.AppendLine($"--- Salles du donjon Jondo {dj.Id} « {dj.Nom} » (un groupe = une possibilité tirée au hasard) :");
                foreach (var s in dj.Salles.OrderBy(s => s.Index))
                {
                    var groupes = s.Groupes.Take(4).Select(g => string.Join(", ", g.GroupBy(x => x).Select(x => NomMonstre(x.Key) + (x.Count() > 1 ? $" x{x.Count()}" : ""))));
                    sb.AppendLine($"  Salle {s.Index}{(s.Boss ? " (salle du boss)" : "")} : {string.Join(" // ", groupes.Select(x => "[" + x + "]"))}{(s.Groupes.Count > 4 ? $" (+{s.Groupes.Count - 4} autres groupes)" : "")}");
                }
                sb.AppendLine();
            }
            sb.AppendLine("--- Monstres (données Jondo) :");
            var vus = new HashSet<(int, int)>();              // a sub-spell is detailed once per file
            var comportements = new Dictionary<int, int>();   // behaviour level -> first monster that has it
            string nom = $"{n:000} {Regex.Replace(p.Nom, @"[\\/:*?""<>|]", "_")}.txt";
            foreach (var m in p.Monstres.Concat(p.Boss).Distinct().Where(monstres.ContainsKey))
            {
                if (dejaDetailles.TryGetValue(m, out var ou))
                {
                    sb.AppendLine();
                    sb.AppendLine($"#{m} {NomMonstre(m)} — {(p.Boss.Contains(m) ? "BOSS" : "monstre")} : déjà détaillé dans « {ou} » (sa mécanique s'écrit là-bas, une seule fois)");
                    continue;
                }
                dejaDetailles[m] = nom;
                FicheMonstre(sb, m, p.Boss.Contains(m) ? "BOSS" : "monstre", vus, comportements);
            }
            // their summons: no line of their own on the page, their mechanic is told in their summoner's (detailed in every file that needs it)
            var surLaPage = new HashSet<int>(p.Monstres.Concat(p.Boss));
            var file = new Queue<(int id, int par, int prof)>();
            foreach (var m in surLaPage.Where(monstres.ContainsKey)) foreach (var s in InvocationsDe(m)) file.Enqueue((s, m, 1));
            var invoques = new HashSet<int>();
            while (file.Count > 0)
            {
                var (s, par, prof) = file.Dequeue();
                if (surLaPage.Contains(s) || !monstres.ContainsKey(s) || !invoques.Add(s)) continue;
                if (invoques.Count == 1)
                {
                    sb.AppendLine();
                    sb.AppendLine("--- Invocations de ces monstres (pas de ligne à elles sur la page : leur mécanique se raconte dans celle de leur invocateur) :");
                }
                FicheMonstre(sb, s, $"INVOCATION de #{par} {NomMonstre(par)}", vus, comportements);
                if (prof < 3) foreach (var s2 in InvocationsDe(s)) file.Enqueue((s2, s, prof + 1));
            }
            File.WriteAllText(Path.Combine(dossier, nom), sb.ToString(), new UTF8Encoding(false));
            index.AppendLine($"{nom}\t{p.Nom}\t{p.Niveau}\t{string.Join(",", p.Boss)}\t{string.Join(",", p.Monstres)}\t{sb.Length}");
        }
        File.WriteAllText(Path.Combine(dossier, "_index.tsv"), index.ToString(), new UTF8Encoding(false));
        Ligne($"Dossiers de relecture : {n} dans {dossier}");
    }

    void FicheMonstre(StringBuilder sb, int id, string role, HashSet<(int, int)> vus, Dictionary<int, int> comportements)
    {
        var m = monstres[id];
        sb.AppendLine();
        sb.AppendLine($"#{id} {NomMonstre(id)} — {role}, niveau {m.Niveau}, famille {NomRace(m.Race) ?? m.Race.ToString()}");
        sb.AppendLine($"  Capacités calculées : {Capacites(id)}");
        if (docWakfu.TryGetValue(id, out var doc))
            sb.AppendLine($"  Document « Donjon Wakfu.docx » (intention de la créatrice, retours appliqués compris) : {doc}");
        sb.AppendLine("  Sorts (grade utilisé, effets montrés par le jeu) :");
        foreach (var (sort, grade) in m.Liste)
        {
            var g = GradeDe(sort, grade);
            if (g == null) continue;
            var lignes = Afficher(g.Effets, new HashSet<(int, int)> { (sort, g.Numero) }, 0, false, out _)
                .Select(x => x.Operator == "/" ? x.Label : $"{x.Operator}{(x.Min == x.Max ? x.Min?.ToString() : $"{x.Min} à {x.Max}")} {x.Label}".Trim());
            string po = g.PoMin == g.PoMax ? $"PO {g.PoMax}" : $"PO {g.PoMin}-{g.PoMax}";
            string limites = (g.LancersTour > 0 ? $", {g.LancersTour}/tour" : "") + (g.LancersCible > 0 ? $", {g.LancersCible}/cible" : "");
            string drapeaux = drapeauxSorts.TryGetValue(sort, out var d) ? $" [règles de notre code : {string.Join(", ", d)}]" : "";
            sb.AppendLine($"    - {NomSort(sort)} [{sort} g{g.Numero}] ({g.Pa} PA, {po}{limites}){drapeaux} : {string.Join(" ; ", lignes)}");
        }
        if (sortsAuto.TryGetValue(id, out var autos))
        {
            sb.AppendLine("  Sorts automatiques (lancés par notre code serveur, hors tour normal) :");
            foreach (var a in autos)
            {
                int sort = (int?)a["sort"] ?? 0, grade = Math.Max(1, (int?)a["grade"] ?? 1);
                sb.AppendLine($"    * « {NomSort(sort)} » [{sort} g{grade}] : {QuandAuto(a)}");
                if (sort > 0 && vus.Add((sort, grade))) ArbreLisible(sb, sort, grade, "        ", 0, vus);
                else if (sort > 0) sb.AppendLine("        (déjà détaillé plus haut)");
            }
        }
        if (m.Comportement > 0)
        {
            var (sort, grade) = NiveauDeSort(m.Comportement);
            if (sort > 0)
            {
                sb.AppendLine($"  Comportement (sort lancé par Jondo au début du combat, ses lignes à déclencheur restent armées) : « {NomSort(sort)} » [{sort} g{grade}]");
                if (comportements.TryGetValue(m.Comportement, out var autre))
                    sb.AppendLine($"    (même comportement que #{autre} {NomMonstre(autre)}, détaillé plus haut)");
                else
                {
                    comportements[m.Comportement] = id;
                    vus.Add((sort, grade));
                    ArbreLisible(sb, sort, grade, "    ", 0, vus);
                }
            }
        }
        else sb.AppendLine("  Comportement : aucun");
    }

    /// <summary>Monsters a monster can bring into the fight: summon effects of its spells, behaviour and automatic spells (sub-spells followed).</summary>
    List<int> InvocationsDe(int id)
    {
        var res = new List<int>();
        if (!monstres.TryGetValue(id, out var m)) return res;
        var vusS = new HashSet<(int, int)>();
        void Scanner(int sort, int grade, int prof)
        {
            if (sort <= 0 || prof > 4 || !vusS.Add((sort, grade))) return;
            var g = GradeDe(sort, grade);
            if (g == null) return;
            foreach (var e in g.Effets)
            {
                if (Invocations.Contains(e.EffectId) && e.DiceNum > 0) { if (!res.Contains(e.DiceNum)) res.Add(e.DiceNum); }
                else if ((EffetsLanceSort.Contains(e.EffectId) || EffetsPiege.Contains(e.EffectId)) && e.DiceNum > 0)
                    Scanner(e.DiceNum, Math.Max(1, e.DiceSide), prof + 1);
            }
        }
        foreach (var (s, g) in m.Liste) Scanner(s, g, 0);
        if (m.Comportement > 0) { var (s, g) = NiveauDeSort(m.Comportement); Scanner(s, g, 0); }
        if (sortsAuto.TryGetValue(id, out var autos))
            foreach (var a in autos) Scanner((int?)a["sort"] ?? 0, Math.Max(1, (int?)a["grade"] ?? 1), 0);
        return res;
    }

    readonly Dictionary<int, List<JsonObject>> sortsAuto = new();
    readonly Dictionary<int, List<string>> drapeauxSorts = new();

    /// <summary>
    /// Our monsters' automatic spells (Nos ajouts, field sortsAutomatiques of the monster sheets, installed in
    /// Jondo\datos\nos_ajouts_sorts_automatiques.json and cast by our server hook) and the spell rules of the same file.
    /// </summary>
    void ChargerSortsAutomatiques(string chemin)
    {
        if (!File.Exists(chemin)) { Ligne("  (pas de sorts automatiques : " + chemin + " absent)"); return; }
        var j = JsonNode.Parse(File.ReadAllText(chemin)) as JsonObject;
        if (j?["monstres"] is JsonObject ms)
            foreach (var (cle, v) in ms)
                if (int.TryParse(cle, out var id) && v is JsonArray a)
                    sortsAuto[id] = a.OfType<JsonObject>().ToList();
        foreach (var (champ, texte) in new[] {
            ("sortsEnPremier", "lancé en premier dans son tour"),
            ("sortsSiEnnemiAuContact", "lancé seulement si un ennemi est au contact"),
            ("sortsMarqueQuiSeRetire", "la marque se retire"),
            ("sortsCumulMultiplicatif", "cumul multiplicatif") })
        {
            var ids = j?[champ] switch
            {
                JsonArray a => a.Select(x => (int?)x ?? 0),
                JsonValue v => new[] { (int?)v ?? 0 },
                _ => Enumerable.Empty<int>(),
            };
            foreach (var s in ids.Where(s => s > 0))
            {
                if (!drapeauxSorts.TryGetValue(s, out var l)) drapeauxSorts[s] = l = new();
                l.Add(texte);
            }
        }
        Ligne($"Sorts automatiques de nos monstres : {sortsAuto.Count} monstre(s)");
    }

    string QuandAuto(JsonObject a)
    {
        int tousLes = (int?)a["tousLes"] ?? 1, premier = (int?)a["premier"] ?? 1, tours = (int?)a["tours"] ?? 1;
        int seuil = (int?)a["apresSeuil"] ?? 0, siMoinsDe = (int?)a["siMoinsDeMonstre"] ?? 0, nombre = (int?)a["siMoinsDeNombre"] ?? 0;
        string moment = (string)a["moment"] switch
        {
            "debut" => "au début de son tour",
            "fin" => "à la fin de son tour",
            "combat" => "au début du combat (ou dès qu'il arrive s'il est invoqué)",
            "debutTourJoueur" => "au début du tour de chaque joueur",
            "auBoutDe" => $"au bout de {tours} tour(s)",
            var x => "moment " + x,
        };
        string rythme = (string)a["moment"] is "debut" or "fin" && (tousLes > 1 || premier > 1) ? $", tous les {tousLes} tour(s) à partir de son tour {premier}" : "";
        string cible = (string)a["cible"] switch
        {
            "soi" => "sur lui-même",
            "aleatoire" => "sur un ennemi au hasard",
            "centre" => "au centre du terrain",
            "adjacente" => "sur une case adjacente",
            "adjacenteAllie" => "sur un allié adjacent",
            "contactEnnemiAligne" => "sur un ennemi au contact et aligné",
            var x => "cible " + x,
        };
        string rep = (string)a["repetition"] == "joueursVivants" ? ", répété une fois par joueur vivant" : "";
        string cond = (siMoinsDe > 0 ? $", seulement s'il y a moins de {nombre} « {NomMonstre(siMoinsDe)} » en jeu" : "")
            + (seuil > 0 ? $", seulement après le seuil de PV posé par « {NomSort(seuil)} » [{seuil}]" : "");
        return moment + rythme + ", " + cible + rep + cond;
    }

    /// <summary>The behaviour spell, row by row, in French: [trigger] effect -> who (zone, duration).</summary>
    void ArbreLisible(StringBuilder sb, int sortId, int grade, string indent, int profondeur, HashSet<(int, int)> vus)
    {
        var g = GradeDe(sortId, grade);
        if (g == null) { sb.AppendLine(indent + $"(sort {sortId} grade {grade} introuvable)"); return; }
        foreach (var e in g.Effets)
        {
            if (Bruit(e)) continue;
            string quand = string.IsNullOrEmpty(e.Declencheurs) || e.Declencheurs == "I" ? "" : $"[{DeclencheurLisible(e.Declencheurs)}] ";
            bool lance = EffetsLanceSort.Contains(e.EffectId), piege = EffetsPiege.Contains(e.EffectId);
            string quoi;
            if (lance) quoi = $"lance « {NomSort(e.DiceNum)} » [{e.DiceNum} g{Math.Max(1, e.DiceSide)}]{QuiLance(e)}";
            else if (piege) quoi = $"{(e.EffectId == 400 ? "pose un piège" : e.EffectId == 2022 ? "pose une rune" : "pose un glyphe")} « {NomSort(e.DiceNum)} » [{e.DiceNum} g{Math.Max(1, e.DiceSide)}]";
            else if (e.EffectId == 950 || e.EffectId == 951 || e.EffectId == 952)
            {
                string etat = NomEtat(e.Value);
                quoi = (e.EffectId == 950 ? "état" : e.EffectId == 951 ? "retire l'état" : "désactive l'état") + (etat != null ? $" « {etat} »" : $" technique #{e.Value}");
            }
            else quoi = SansBalises(Phrase(e) ?? TexteEffet(e.EffectId)) ?? $"effet {e.EffectId}";
            string duree = e.Duration < 0 ? ", permanent" : e.Duration > 0 && !(quoi.EndsWith("tour)") || quoi.EndsWith("tours)")) ? $", {e.Duration} tour(s)" : "";
            string delai = e.Delai > 0 ? $", au bout de {e.Delai} tour(s)" : "";
            string zone = ZoneLisible(e);
            sb.AppendLine($"{indent}{quand}{quoi} -> {MasqueLisible(e.Masque)}{zone}{delai}{duree}");
            if ((lance || piege) && e.DiceNum > 0)
            {
                var cle = (e.DiceNum, Math.Max(1, e.DiceSide));
                if (profondeur >= 5) { sb.AppendLine(indent + "    (suite non détaillée : trop profond)"); continue; }
                if (!vus.Add(cle)) { sb.AppendLine(indent + "    (déjà détaillé plus haut)"); continue; }
                ArbreLisible(sb, e.DiceNum, cle.Item2, indent + "    ", profondeur + 1, vus);
            }
        }
    }

    /// <summary>Rows that say nothing about the fight: looks, colours, size, "no further effect".</summary>
    bool Bruit(Brut e) => e.EffectId is 149 or 333 or 335 or 666 or 1060 or 3792 or 3793
       ;

    /// <summary>
    /// Who casts the child spell and at what, after Jondo's own table (EffectEngine.Familia: does the candidate cast it, what it
    /// aims at). Added on 2026-12-09: the review files wrote all of them as "he casts it on these targets", which hid that 2160
    /// takes ONE target, the nearest, and that with 792 and its cousins each target casts the child itself.
    /// A 1017 aimed at the bearer himself on a hook that a blow, a push or a death sets off is cast at the one who set it off:
    /// EffectEngine never lets a child's caster be its target, and puts the triggering attacker in his place (Morve érosive's
    /// Érosion goes to the pusher, Appel mortel de la Lune kills the killer). Not at the start or end of a turn, nor in a
    /// nested cast, which Jondo resolves as a plain cast.
    /// </summary>
    static string QuiLance(Brut e)
    {
        if (e.EffectId is 1017 or 2017 && SurLuiSeul(e.Masque) && SurUnCoup(e.Declencheurs))
            return " (il le lance sur celui qui a déclenché)";
        return QuiLanceSelonEffet(e);
    }

    /// <summary>Whether the bearer himself is among the candidates: a "c" or "C" class. The longer tokens (E1200, e76, F5819,
    /// *E1200) only filter, and on a hook the candidate is the bearer alone (soloAlObjetivo), so "lui-même, alliés" counts too.</summary>
    static bool SurLuiSeul(string masque) =>
        (masque ?? "").Split(',').Any(t => t.Trim() is "c" or "C");

    static bool SurUnCoup(string declencheurs) =>
        (declencheurs ?? "").Split('|').Select(t => t.Trim()).Any(t => t.Length > 0 && t is not ("I" or "TB" or "TE"));

    static string QuiLanceSelonEffet(Brut e) => e.EffectId switch
    {
        792 or 793 or 2792 or 2793 or 2795 => " (chaque cible se le lance)",
        2160 => " (sur la seule cible la plus proche)",
        1017 or 2017 => " (chaque cible le lance sur lui)",
        2794 => " (chaque cible le lance sur la case visée)",
        2960 => " (sur la case visée)",
        1018 => " (lancé sur chaque cible par celui qui a déclenché)",
        1019 => " (celui qui a déclenché se le lance)",
        _ => "",
    };

    /// <summary>
    /// The zone in words, after Jondo's Zone.cs. Fixed on 2026-12-09: 'I' is every cell at P1 steps or more (I0 = the whole
    /// map) and was written "tout le terrain"; L and '/' are one line and T and '-' one perpendicular line, also at 63 (a line
    /// to the edge of the map, not the whole map); '-' used to read "diagonale".
    /// </summary>
    static string ZoneLisible(Brut e)
    {
        char s = (char)e.Shape;
        if (s == 'A' || s == 'a') return " (tout le terrain)";
        if (s == 'I') return e.P1 <= 0 ? " (tout le terrain)" : $" (à {e.P1} cases ou plus)";
        if (s is 'L' or 'l' or '/') return e.P1 >= 63 ? " (ligne jusqu'au bord)" : $" (ligne {e.P1})";
        if (s is 'T' or '-') return e.P1 >= 63 ? " (ligne perpendiculaire jusqu'au bord)" : $" (ligne perpendiculaire {e.P1})";
        if (e.P1 >= 63) return " (tout le terrain)";
        return s switch
        {
            'P' => "",
            'C' => $" (cercle {e.P1})",
            'X' => $" (croix {e.P1})",
            'G' => $" (carré {e.P1})",
            'O' => $" (anneau {e.P1})",
            'Q' => $" (croix vide {e.P1})",
            'V' => $" (cône {e.P1})",
            '+' => $" (croix diagonale {e.P1})",
            '#' => $" (diagonales {e.P1})",
            '*' => $" (étoile {e.P1})",
            'U' => $" (demi-cercle {e.P1})",
            'D' => $" (damier {e.P1})",
            'R' => $" (rectangle {e.P1}x{e.P2})",
            'W' => $" (carré {e.P1} sans les diagonales)",   // Jondo Zone.cs SquareWithoutDiagonals
            'Z' => $" (hors du cercle {e.P1})",               // Jondo Zone.cs OutsideComplexCircle
            _ => $" (zone {s}{e.P1})",
        };
    }

    string MasqueLisible(string masque)
    {
        var res = new List<string>();
        foreach (var t0 in (masque ?? "").Split(','))
        {
            var t = t0.Trim();
            if (t.Length == 0) continue;
            string x = t switch
            {
                "a" => "alliés (lui compris)",
                "A" => "ennemis",
                "g" => "alliés (sauf lui)",
                "c" or "C" => "lui-même",
                "O" => "CELUI QUI A DÉCLENCHÉ (l'attaquant)",
                "i" or "j" or "d" => "ses invocations / invocations alliées",
                "I" or "J" or "D" => "invocations ennemies",
                "l" or "h" => "joueurs alliés",
                "L" or "H" => "joueurs ennemis",
                "m" => "monstres alliés",
                "M" => "monstres ennemis",
                "K" => "celui qu'il porte",
                "U" => "la nouvelle invocation",
                "P" => "(les siens, porteurs)",
                "Def" => "défenseurs",
                "Atq" => "attaquants",
                _ => null,
            };
            if (x == null && t.Length > 1)
            {
                bool lanceur = t[0] == '*';
                string u = lanceur ? t[1..] : t;
                if (u.Length > 1 && int.TryParse(u[1..], out var n))
                    x = u[0] switch
                    {
                        'F' => $"monstre « {NomMonstre(n)} »",
                        'f' => $"sauf « {NomMonstre(n)} »",
                        'E' => $"{(lanceur ? "si LUI a" : "s'il a")} l'état « {NomEtat(n) ?? "#" + n} »",
                        'e' => $"{(lanceur ? "si LUI n'a pas" : "s'il n'a pas")} l'état « {NomEtat(n) ?? "#" + n} »",
                        'V' => $"si PV ≤ {n} %",
                        'v' => $"si PV > {n} %",
                        'Z' => $"si état d'invocation {n}",
                        'z' => $"sauf état d'invocation {n}",
                        _ => null,
                    };
            }
            res.Add(x ?? t);
        }
        return res.Count == 0 ? "tous ceux de la zone" : string.Join(", ", res);
    }

    string DeclencheurLisible(string trig)
    {
        var res = new List<string>();
        foreach (var t0 in trig.Split('|'))
        {
            var t = t0.Trim();
            if (t.Length == 0) continue;
            string x = t switch
            {
                "I" => "aussitôt",
                "TB" => "au début du tour du porteur",
                "TE" => "à la fin du tour du porteur",
                "D" or "DBE" => "quand le porteur subit des dommages",
                "DM" or "DCAC" => "quand le porteur est frappé en mêlée",
                "DR" => "quand le porteur est frappé à distance",
                "DS" => "quand le porteur subit des dommages de sort",
                "DBA" => "quand un allié frappe le porteur",
                "DN" => "quand le porteur subit des dommages Neutre",
                "DE" => "quand le porteur subit des dommages Terre",
                "DF" => "quand le porteur subit des dommages Feu",
                "DW" => "quand le porteur subit des dommages Eau",
                "DA" => "quand le porteur subit des dommages Air",
                "CDN" or "CDE" or "CDF" or "CDW" or "CDA" => "quand le porteur inflige des dommages " + (t[2] switch { 'N' => "Neutre", 'E' => "Terre", 'F' => "Feu", 'W' => "Eau", _ => "Air" }),
                "CDM" => "quand le porteur frappe en mêlée",
                "CDR" => "quand le porteur frappe à distance",
                "X" => "à la mort du porteur",
                "IOFF" => "quand le porteur redevient visible",
                "CCMPARR" => "à chaque case parcourue",
                "CMPARR" => "pour chaque PM utilisé",
                "H" => "quand le porteur est soigné",
                "CH" => "quand le porteur soigne",
                "P" => "quand le porteur est poussé",
                "TP" => "quand le porteur est téléporté",
                "M" => "quand le porteur est déplacé",
                "MA" => "quand le porteur est attiré",
                "MS" => "quand le porteur échange de position",
                "PD" => "quand le porteur subit des dommages de poussée",
                "PPD" => "quand un poussé percute le porteur",
                "PMD" => "quand le porteur, poussé, percute un combattant",
                "APA" => "quand le porteur perd des PA",
                "MPA" => "quand le porteur perd des PM",
                "DIS" => "quand le porteur est désenvoûté",
                "CI" => "quand le porteur invoque",
                "DT" => "quand le porteur subit les dommages d'un piège",
                "CC" => "quand le porteur fait un coup critique",
                "PO" => "quand le porteur déplace quelqu'un",
                "CPD" => "quand le porteur inflige des dommages de poussée",
                "R" => "quand le porteur perd de la portée",
                "CAPAS" => "quand le porteur retire des PA",
                "CMPAS" => "quand le porteur retire des PM",
                "K" => "quand le porteur tue",
                "CS" => "quand le porteur pose un bouclier",
                _ => null,
            };
            if (x == null)
            {
                if (t.StartsWith("TR") && int.TryParse(t[2..], out var s)) x = $"quand les PV du porteur franchissent le seuil posé par « {NomSort(s)} » [{s}]";
                else if (t.StartsWith("EON") && int.TryParse(t[3..], out var e1)) x = $"quand le porteur reçoit l'état « {NomEtat(e1) ?? "#" + e1} »";
                else if (t.StartsWith("EACT") && int.TryParse(t[4..], out var e3)) x = $"quand l'état « {NomEtat(e3) ?? "#" + e3} » s'active sur le porteur";
                else if (t.StartsWith("EOFF") && int.TryParse(t[4..], out var e2)) x = $"quand le porteur perd l'état « {NomEtat(e2) ?? "#" + e2} »";
                else if (t.StartsWith("EK:")) x = $"quand meurt : {MasqueLisible(t[3..])}";
                else if (t.StartsWith("EC:"))
                {
                    var c = t[3..].Split(':');
                    x = c.Length == 2 ? $"quand le nombre de [{MasqueLisible(c[1])}] devient {c[0]}" : $"compte {t}";
                }
                else x = $"code {t}";
            }
            res.Add(x);
        }
        return string.Join(" OU ", res);
    }

    // ---------- pictures ----------

    void IconesMonstres(SortedSet<int> cites, JsonObject wiki, string bundle, string dossier)
    {
        // every monster picture of the wiki: the ones the pages cite, the ones the other lists show, and any
        // {icon:icons/monsters/<id>.png} written in another page's text (app.js and wiki.json are the only users)
        var voulus = new SortedSet<int>(cites);
        foreach (var cle in new[] { "dungeons", "anomalies", "avis" })
            foreach (var n in wiki[cle] as JsonArray ?? new JsonArray())
                if (n?["monsterId"] is JsonNode v && v.GetValueKind() == JsonValueKind.Number) voulus.Add(v.GetValue<int>());
        foreach (Match x in Regex.Matches(wiki.ToJsonString(), @"icons/monsters/(\d+)\.png")) voulus.Add(int.Parse(x.Groups[1].Value));
        Directory.CreateDirectory(dossier);
        // pictures no page shows any more (2.73 leftovers): removed, git keeps them
        var orphelines = Directory.GetFiles(dossier, "*.png")
            .Where(f => int.TryParse(Path.GetFileNameWithoutExtension(f), out var i) && !voulus.Contains(i)).ToList();
        foreach (var f in orphelines) File.Delete(f);
        if (orphelines.Count > 0) Ligne($"Images de monstres retirées (plus aucune page ne les montre) : {orphelines.Count}");
        // super bosses and titans: a second, larger picture (icons\monsters\grand) for their card
        var grands = (wiki["dungeons"] as JsonArray ?? new JsonArray()).Where(n => n?["special"] != null).Select(n => n["monsterId"].GetValue<int>()).ToHashSet();
        string dossierGrand = Path.Combine(dossier, "grand");
        Directory.CreateDirectory(dossierGrand);
        foreach (var f in Directory.GetFiles(dossierGrand, "*.png"))
            if (int.TryParse(Path.GetFileNameWithoutExtension(f), out var i) && !grands.Contains(i)) File.Delete(f);
        // pictures drawn by hand that replace the game's (wiki\images-monstres\<id>.png and grand\<id>.png): Zuhul's whole
        // body, whose official picture is his mask alone
        string aNous = Path.Combine(o.Sortie, "outils", "WawaSync", "wiki", "images-monstres");
        byte[] ANous(string rel) => File.Exists(Path.Combine(aNous, rel)) ? File.ReadAllBytes(Path.Combine(aNous, rel)) : null;
        int ecrites = 0, identiques = 0, ajouts = 0;
        var manquants = new List<int>();
        using (var ic = new Client.Icones(bundle, Path.Combine(o.Ajouts ?? "", "pictos"), "2x", "monster_"))
            foreach (var id in voulus)
            {
                if (!monstres.TryGetValue(id, out var m) || m.Gfx <= 0) { manquants.Add(id); continue; }
                if (ic.Source(m.Gfx) == "ajouts") ajouts++;
                byte[] png;
                try { png = ANous(id + ".png") ?? ic.Png(m.Gfx, 96); }
                catch (Exception ex) { Ligne($"  image du monstre {id} (gfx {m.Gfx}) illisible : {ex.Message}"); png = null; }
                if (png == null) { manquants.Add(id); continue; }
                if (EcrireSiChange(Path.Combine(dossier, id + ".png"), png, false)) ecrites++; else identiques++;
                if (grands.Contains(id) && (ANous(Path.Combine("grand", id + ".png")) ?? ic.Png(m.Gfx, 192)) is byte[] grand) EcrireSiChange(Path.Combine(dossierGrand, id + ".png"), grand, false);
            }
        Ligne($"Images de monstres (2x, réduites à 96 px) : {voulus.Count} nécessaires, {ecrites} écrites, {identiques} inchangées, {ajouts} venant de nos ajouts, {manquants.Count} introuvables");
        if (manquants.Count > 0) Ligne($"  introuvables (image 2.73 gardée si elle existe) : {string.Join(", ", manquants)}");
    }
}
