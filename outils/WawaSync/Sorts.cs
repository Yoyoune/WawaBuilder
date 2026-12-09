using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;

namespace WawaSync;

/// <summary>
/// Jondo -> WawaBuilder spells (asked by the user on 2026-12-08: « mets à jour les spells aussi des classes + sorts
/// communs »). Writes data/spells.json (the classes, then "Sorts communs"), data/bellaphone.json (the Bellaphone's six
/// Bellaura, our design) and icons/spells/&lt;iconId&gt;.png, in the JSON shapes of the Askawawa 2.73 exporter that app.js
/// reads.
///
/// What a class has is what Jondo gives it: datos\spell_variants.json (one pair base/variant per spell slot, breedId 19 =
/// common spells, a pair whose name starts with "[!]" is unreleased and skipped, like SpellTable.cs), SpellTemplates
/// (name, description, icon), SpellLevels (one row per grade). Builder class ids are kept (saved builds and the
/// SmallHead_&lt;id*10&gt; pictures use them): Forgelance = 19 (Jondo 20), Shinra = 20 (Jondo 22), Bellaphone = 21, common
/// spells = -1 (Jondo 19).
///
/// Effects shown on a grade = what the Dofus 3 client's tooltip shows: the rows whose m_flags has bit 1
/// (VisibleInTooltip; the "for client only" copies of what a sub-spell does are such rows). Then, 2.73 rules:
///  - a real characteristic (Characteristic != 0, cosmetic 38 excluded) or a damage/steal/heal roll (category 2):
///    the 2.73 builder's wording when it had the effect (table below: app.js and its damage simulator know it),
///    else the client's French text without its template, rolls parenthesized "(dommages Feu)";
///  - traps and glyphs (400, 401, 402, 1091, 1165: dice = triggered spell, side = its 1-based grade) are replaced by
///    what the triggered spell does (depth 6, cycles cut), from its normal effects even on the critical list;
///  - anything else the tooltip shows (states, summons, shields, teleports...) becomes a text line: operator "/",
///    label = the client's sentence with its numbers, state, monster or spell names filled in (app.js prints it as is).
/// </summary>
public sealed partial class Sorts
{
    readonly Options o;
    readonly StringBuilder rap = new();

    /// <summary>Builder class (id, name) and the Jondo breed that feeds it.</summary>
    static readonly (int id, string nom, int race)[] Classes =
    {
        (1, "Féca", 1), (2, "Osamodas", 2), (3, "Enutrof", 3), (4, "Sram", 4), (5, "Xélor", 5), (6, "Ecaflip", 6),
        (7, "Eniripsa", 7), (8, "Iop", 8), (9, "Crâ", 9), (10, "Sadida", 10), (11, "Sacrieur", 11), (12, "Pandawa", 12),
        (13, "Roublard", 13), (14, "Zobal", 14), (15, "Steamer", 15), (16, "Eliotrope", 16), (17, "Huppermage", 17),
        (18, "Ouginak", 18), (19, "Forgelance", 20), (20, "Shinra", 22), (21, "Bellaphone", 21), (-1, "Sorts communs", 19),
    };

    /// <summary>
    /// The Bellaphone's Bellauras (Nos ajouts\la-source\outils\lasource\Bellaphone.cs, « ça on touche pas »): the
    /// Bellaura spell (sets its state), the halo entry spell (what allies and enemies get inside the halo), the switch
    /// spell of the class (its icon and text in the builder) and the ultimate (grade 5) Sérénade casts while it is
    /// active. Builder keys = app.js BELLAURA_ICON_ORDER.
    /// </summary>
    static readonly (string cle, int sort, int entree, int changement, int ultime)[] Bellauras =
    {
        ("ebene", 33262, 33270, 50143, 33233), ("ivoire", 33263, 33271, 50144, 33227), ("pourpre", 33264, 33272, 50145, 33220),
        ("ocre", 33265, 33273, 50146, 33208), ("turquoise", 33266, 33274, 50147, 33214), ("emeraude", 33267, 33275, 50148, 33202),
    };
    const int Serenade = 33310, GradeUltime = 5;

    /// <summary>The 2.73 builder's spell effect wording (label, operator), taken from its spells.json/bellaphone.json.</summary>
    static readonly Dictionary<int, (string label, string op)> Libelles273 = new()
    {
        [5] = ("Repousse de  case(s)", null),
        [89] = ("% des PV de l'attaquant (dommages Neutre)", null),
        [91] = ("(vol Eau)", null),
        [92] = ("(vol Terre)", null),
        [93] = ("(vol Air)", null),
        [94] = ("(vol Feu)", null),
        [96] = ("(dommages Eau)", null),
        [97] = ("(dommages Terre)", null),
        [98] = ("(dommages Air)", null),
        [99] = ("(dommages Feu)", null),
        [100] = ("(dommages Neutre)", null),
        [108] = ("(soins Feu)", null),
        [111] = ("PA", "+"),
        [112] = ("Dommage", "+"),
        [115] = ("% Critique", "+"),
        [116] = ("- Portée", "-"),
        [117] = ("Portée", "+"),
        [118] = ("Force", "+"),
        [119] = ("Agilité", "+"),
        [123] = ("Chance", "+"),
        [126] = ("Intelligence", "+"),
        [128] = ("PM", "+"),
        [138] = ("Puissance", "+"),
        [145] = ("- Dommage", "-"),
        [152] = ("- Chance", "-"),
        [154] = ("- Agilité", "-"),
        [155] = ("- Intelligence", "-"),
        [157] = ("- Force", "-"),
        [160] = ("Esquive PA", "+"),
        [161] = ("Esquive PM", "+"),
        [162] = ("- Esquive PA", "-"),
        [163] = ("- Esquive PM", "-"),
        [168] = ("- PA", "-"),
        [169] = ("- PM", "-"),
        [171] = ("-% Critique", "-"),
        [182] = ("Invocation", "+"),
        [186] = ("- Puissance", "-"),
        [210] = ("% Résistance Terre", "+"),
        [211] = ("% Résistance Eau", "+"),
        [212] = ("% Résistance Air", "+"),
        [213] = ("% Résistance Feu", "+"),
        [214] = ("% Résistance Neutre", "+"),
        [215] = ("-% Résistance Terre", "-"),
        [216] = ("-% Résistance Eau", "-"),
        [217] = ("-% Résistance Air", "-"),
        [218] = ("-% Résistance Feu", "-"),
        [219] = ("-% Résistance Neutre", "-"),
        [226] = ("Puissance (pièges)", "+"),
        [265] = ("Dommages réduits de", "+"),
        [266] = ("Vole  Chance", null),
        [268] = ("Vole  Agilité", null),
        [269] = ("Vole  Intelligence", null),
        [271] = ("Vole  Force", null),
        [279] = ("% des PV manquants de l'attaquant (dommages Neutre)", null),
        [411] = ("- Retrait PA", "-"),
        [413] = ("- Retrait PM", "-"),
        [414] = ("Dommage Poussée", "+"),
        [416] = ("Résistance Poussée", "+"),
        [417] = ("- Résistance Poussée", "-"),
        [420] = ("Résistance Critiques", "+"),
        [752] = ("Fuite", "+"),
        [753] = ("Tacle", "+"),
        [754] = ("- Fuite", "-"),
        [755] = ("- Tacle", "-"),
        [776] = ("% Érosion", "-"),
        [1013] = ("(% PM restants, dommages Air)", null),
        [1016] = ("(% PM restants, dommages Terre)", null),
        [1033] = ("-% Vitalité", "-"),
        [1048] = ("-% PV", "-"),
        [1060] = ("Augmente la taille.", null),
        [1076] = ("% Résistance", "+"),
        [1078] = ("% Vitalité", "+"),
        [1079] = ("- PA", "-"),
        [1080] = ("- PM", "-"),
        [1092] = ("% des PV érodés de la cible (dommages Neutre)", null),
        [1118] = ("% des PV érodés du lanceur (dommages Neutre)", null),
        [1166] = ("Puissance (glyphes)", "+"),
        [1171] = ("Augmente les dommages finaux occasionnés de %", "+"),
        [1172] = ("Réduit les dommages finaux occasionnés de %", "-"),
        [1223] = ("Renvoie % des dommages subis", null),
        [2020] = ("Soigne % des dommages subis", null),
        [2800] = ("% Dommages mêlée", "+"),
        [2802] = ("-% Résistance mêlée", "-"),
        [2803] = ("% Résistance mêlée", "+"),
        [2804] = ("% Dommages distance", "+"),
        [2806] = ("-% Résistance distance", "-"),
        [2807] = ("% Résistance distance", "+"),
        [2812] = ("% Dommages aux sorts", "+"),
        [2822] = ("(dommages Meilleur élément)", null),
        [2828] = ("(vol Meilleur élément)", null),
        [2844] = ("% Vitalité", "+"),
        [2853] = ("-% Fuite", "-"),
        [2971] = ("Augmente les soins finaux occasionnés de %", "+"),
        [2973] = ("Soigne % des dommages occasionnés", null),
        [2998] = ("(soins Eau)", null),
        [2999] = ("(soins Air)", null),
        [3000] = ("(soins Terre)", null),
        [3002] = ("(soins Meilleur élément)", null),
    };

    /// <summary>2.73 OperatorOverrides: the "% Résistance" pairs carry the opposite sign in the effect table.</summary>
    static readonly Dictionary<int, string> OperateursForces = new()
    {
        { 2802, "-" }, { 2803, "+" }, { 2806, "-" }, { 2807, "+" }, { 2810, "-" }, { 2811, "+" }, { 2814, "-" }, { 2815, "+" },
    };

    /// <summary>Glyphs and traps: dice = the spell they cast, side = its 1-based grade (2.73 TriggerSpellEffectIds).</summary>
    static readonly HashSet<int> EffetsPiege = new() { 400, 401, 402, 1091, 1165 };

    /// <summary>Effects that cast another spell (dice = spell id, side = 1-based grade), SpellZoneInfo.CastSpellEffectIds.</summary>
    static readonly HashSet<int> EffetsLanceSort = new() { 792, 793, 1017, 1018, 1019, 1160, 1175, 2017, 2160, 2792, 2793, 2794, 2960 };

    /// <summary>Text lines whose #1 is a monster (summons) and those whose #1 is a spell.</summary>
    static readonly HashSet<int> PremierEstMonstre = new() { 180, 181, 185, 405, 621, 1008, 1011, 1097, 1189, 2796 };
    static readonly HashSet<int> PremierEstSort = new()
    {
        280, 281, 282, 283, 284, 285, 286, 287, 288, 289, 290, 291, 292, 293, 294, 295, 296, 297, 298, 1035, 1036, 1044, 1045, 2935,
    };

    /// <summary>States and these effects are always a text line, even where the 2.73 table had them.</summary>
    static readonly HashSet<int> TexteToujours = new() { 150, 950, 951, 952 };

    const int Visible = 1;   // EffectInstanceFlags.VisibleInTooltip

    sealed record Effet(int Characteristic, int Category, int BonusType, long DescriptionId, string Description);

    sealed class Brut
    {
        public int EffectId, Flags, DiceNum, DiceSide, Value, Duration, Shape = 'P', P1, P2;
        /// <summary>Turns before the effect applies (EffectsJson "delay"): Cire Momore's grade-1 « Tue la cible » on every
        /// enemy has 24, a time limit and not an instant kill.</summary>
        public int Delai;
        public string Masque = "", Declencheurs = "";
        public bool EstVisible => (Flags & Visible) != 0;
    }

    sealed class Grade
    {
        public int Numero, Niveau, Pa, PoMin, PoMax, Flags, LancersTour, LancersCible, Cumul, Critique;
        public bool EnLigne, EnDiagonale;
        public List<Brut> Effets = new(), Critiques = new();
    }

    Textes textes;
    readonly Dictionary<int, Effet> effets = new();
    readonly Dictionary<int, (long nom, long desc, int icone)> modeles = new();
    readonly Dictionary<long, string> traductions = new();
    readonly Dictionary<int, long> nomsMonstres = new();
    readonly Dictionary<long, long> nomsEtats = new();
    readonly Dictionary<int, List<Grade>> grades = new();
    SqliteConnection cx;

    // report counters
    readonly SortedDictionary<int, int> libellesCalcules = new(), lignesTexte = new(), ecartes = new();
    readonly Dictionary<int, string> exemplesTexte = new();
    int pieges, piegesIntrouvables;

    public Sorts(Options o) { this.o = o; }

    public int Executer()
    {
        var chrono = System.Diagnostics.Stopwatch.StartNew();
        string db = Path.Combine(o.Jondo, "bases", "world.db");
        string variantes = Path.Combine(o.Jondo, "datos", "spell_variants.json");
        string content = Path.Combine(o.Client, "Dofus_Data", "StreamingAssets", "Content");
        string frBin = Path.Combine(content, "I18n", "fr.bin");
        string bundleSorts = Path.Combine(content, "Picto", "Spells", "spell_assets_2x.bundle");
        foreach (var f in new[] { db, variantes, frBin, bundleSorts })
            if (!File.Exists(f)) throw new FileNotFoundException("Fichier source introuvable : " + f);

        Ligne("");
        Ligne($"WawaSync - sorts de classe Jondo -> WawaBuilder ({DateTime.Now:yyyy-MM-dd HH:mm})");

        try
        {
            Charger(db, content, frBin);

            // ---------- pairs ----------
            var paires = new List<(int id, int race, int baseId, int variante)>();
            using (var doc = JsonDocument.Parse(File.ReadAllText(variantes)))
                foreach (var e in doc.RootElement.GetProperty("references").GetProperty("RefIds").EnumerateArray())
                {
                    if (!e.TryGetProperty("data", out var d) || d.ValueKind != JsonValueKind.Object) continue;
                    if (!d.TryGetProperty("spellIds", out var s) || !s.TryGetProperty("Array", out var a)) continue;
                    var ids = a.EnumerateArray().Where(x => x.TryGetInt32(out _)).Select(x => x.GetInt32()).ToList();
                    if (ids.Count != 2) continue;
                    paires.Add((d.GetProperty("id").GetInt32(), d.GetProperty("breedId").GetInt32(), ids[0], ids[1]));
                }
            Ligne($"spell_variants.json : {paires.Count} paires");

            // ---------- classes ----------
            var classes = new List<ClasseSortie>();
            var icones = new SortedSet<int>();
            int nonSortis = 0;
            foreach (var (id, nom, race) in Classes)
            {
                var classe = new ClasseSortie { Id = id, Name = nom };
                var liste = new List<(int ordre, int niveau, SortSortie sort)>();
                int ordre = 0;
                foreach (var p in paires.Where(x => x.race == race))
                {
                    ordre++;
                    if (NonSorti(p.baseId) || NonSorti(p.variante)) { nonSortis++; Detail($"  paire {p.id} ({nom}) : non sortie (\"[!]\"), ignorée"); continue; }
                    var sb = Sort(p.baseId);
                    if (sb == null) { Ligne($"  ATTENTION paire {p.id} ({nom}) : sort {p.baseId} sans grade, ignorée"); continue; }
                    var sv = SansVariante(p.variante) ? null : Sort(p.variante);
                    if (race == 21 && sv?.Id == Serenade) sv = SerenadeBuilder(sv);
                    sb.Variant = sv;
                    liste.Add((ordre, sb.ObtainLevel, sb));
                }
                // spell book order: by the level the slot unlocks, then as the client declares them
                classe.Spells = liste.OrderBy(x => x.niveau).ThenBy(x => x.ordre).Select(x => x.sort).ToList();
                foreach (var s in classe.Spells) { icones.Add(s.IconId); if (s.Variant != null) icones.Add(s.Variant.IconId); }
                classes.Add(classe);
                Ligne($"  {id,3} {nom,-14} {classe.Spells.Count,2} sorts, {classe.Spells.Count(s => s.Variant != null),2} variantes");
            }
            if (nonSortis > 0) Ligne($"  {nonSortis} paire(s) non sortie(s) ignorée(s)");

            // ---------- Bellaphone ----------
            var bellaphone = BellauraBuilder(icones);

            // ---------- write ----------
            var json = new JsonSerializerOptions { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
            string dataSortie = Path.Combine(o.Sortie, "data");
            EcrireSiChange(Path.Combine(dataSortie, "spells.json"), Encoding.UTF8.GetBytes(JsonSerializer.Serialize(classes, json)));
            if (bellaphone != null)
                EcrireSiChange(Path.Combine(dataSortie, "bellaphone.json"), Encoding.UTF8.GetBytes(JsonSerializer.Serialize(bellaphone, json)));

            if (o.Icones) IconesSorts(icones, Path.Combine(o.Ajouts ?? "", "pictos"), bundleSorts);

            // ---------- report ----------
            Ligne($"Pièges/glyphes remplacés par le sort qu'ils lancent : {pieges} ({piegesIntrouvables} sort(s) lancé(s) introuvable(s))");
            Detail("");
            Detail("Libellés calculés (effets absents du builder 2.73 : id | utilisations | libellé) :");
            foreach (var kv in libellesCalcules) Detail($"  {kv.Key,5} | {kv.Value,4} | {Libelle(kv.Key).label}");
            Detail("Lignes de texte (id | utilisations | exemple) :");
            foreach (var kv in lignesTexte) Detail($"  {kv.Key,5} | {kv.Value,4} | {exemplesTexte.GetValueOrDefault(kv.Key)}");
            Detail("Effets visibles écartés (id | utilisations | texte client) :");
            foreach (var kv in ecartes) Detail($"  {kv.Key,5} | {kv.Value,4} | {TexteEffet(kv.Key)}");
            Detail("");
            Detail("Sorts (classe | id | nom | niveau | grades | effets du dernier grade) :");
            foreach (var c in classes)
                foreach (var s in c.Spells)
                    foreach (var x in new[] { s, s.Variant }.Where(x => x != null))
                    {
                        var g = x.Grades.LastOrDefault();
                        Detail($"  {c.Name} | {x.Id} | {x.Name} | {x.ObtainLevel} | {x.Grades.Count} | " +
                               string.Join(" ; ", (g?.Effects ?? new()).Select(e => e.Operator == "/" ? e.Label : $"{e.Operator}{(e.Min == e.Max ? e.Min?.ToString() : $"{e.Min}-{e.Max}")} {e.Label}")));
                    }
        }
        finally { cx?.Dispose(); }

        Ligne($"Sorts terminés en {chrono.Elapsed.TotalSeconds:F1} s.");
        string dossierRapport = Path.Combine(o.Sortie, "outils", "WawaSync", "rapport");
        Directory.CreateDirectory(dossierRapport);
        File.WriteAllText(Path.Combine(dossierRapport, "derniere-synchro-sorts.txt"), rap.ToString(), new UTF8Encoding(false));
        Console.WriteLine($"Rapport des sorts : {Path.Combine(dossierRapport, "derniere-synchro-sorts.txt")}");
        return 0;
    }

    /// <summary>What the spells and the wiki both read: Jondo's texts, effects, spell and monster names, state names.</summary>
    void Charger(string db, string content, string frBin)
    {
        var cs = new SqliteConnectionStringBuilder { DataSource = db, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString();
        cx = new SqliteConnection(cs);
        cx.Open();
        Requete("SELECT Key, Text FROM Translations", r =>
        {
            if (long.TryParse(r.GetString(0), NumberStyles.Integer, CultureInfo.InvariantCulture, out var k) && !r.IsDBNull(1)) traductions[k] = r.GetString(1);
        });
        Requete("SELECT Id, Characteristic, Category, BonusType, DescriptionId, Description FROM Effects", r =>
            effets[r.GetInt32(0)] = new Effet(Int(r, 1), Int(r, 2), Int(r, 3), r.IsDBNull(4) ? 0 : r.GetInt64(4), r.IsDBNull(5) ? null : r.GetString(5)));
        Requete("SELECT Id, json_extract(Data,'$.nameId'), json_extract(Data,'$.descriptionId'), json_extract(Data,'$.iconId'), NameId FROM SpellTemplates", r =>
        {
            long nom = r.IsDBNull(1) ? (r.IsDBNull(4) ? 0 : r.GetInt64(4)) : r.GetInt64(1);
            modeles[r.GetInt32(0)] = (nom, r.IsDBNull(2) ? 0 : r.GetInt64(2), Int(r, 3));
        });
        Requete("SELECT Id, NameId FROM Monsters", r => nomsMonstres[r.GetInt32(0)] = r.IsDBNull(1) ? 0 : r.GetInt64(1));
        Requete("SELECT Id, NameId FROM MonsterTemplates", r => { if (!r.IsDBNull(1)) nomsMonstres[r.GetInt32(0)] = r.GetInt64(1); });
        textes = new Textes(frBin, Path.Combine(o.Ajouts ?? "", "textes_fr.json"), traductions);
        ChargerEtats(content);
        Ligne($"Jondo : {modeles.Count} sorts, {effets.Count} effets ; {nomsEtats.Count} noms d'états");
    }

    // ---------- spells ----------

    bool NonSorti(int sortId)
    {
        if (!modeles.TryGetValue(sortId, out var m)) return false;
        var es = traductions.GetValueOrDefault(m.nom);
        var fr = textes.Get(m.nom);
        return (es != null && es.StartsWith("[!]")) || (fr != null && fr.StartsWith("[!]"));
    }

    /// <summary>The locked Bellaphone slots (« Sans variante », level 201): the pair has no real variant.</summary>
    bool SansVariante(int sortId)
    {
        var g = Grades(sortId);
        return g.Count == 0 || g[0].Niveau > 200;
    }

    SortSortie Sort(int sortId)
    {
        var gs = Grades(sortId);
        if (gs.Count == 0) return null;
        modeles.TryGetValue(sortId, out var m);
        string nom = textes.Get(m.nom) ?? $"Sort #{sortId}";
        string desc = m.desc > 0 ? textes.Get(m.desc) : null;
        var s = new SortSortie
        {
            Id = sortId,
            Name = nom,
            Description = string.IsNullOrEmpty(desc) ? "" : Synchro.DescriptionSort(nom, desc),
            IconId = m.icone,
            ObtainLevel = gs[0].Niveau,
        };
        foreach (var g in gs) s.Grades.Add(GradeBuilder(g, g.Effets, g.Critiques, false));
        // a Bellaura switch spell: its card says which Bellaura it sets (not the 5 states it removes and 5 cooldowns it fixes)
        if (Bellauras.Any(b => b.changement == sortId))
            foreach (var g in s.Grades)
            {
                g.Effects = g.Effects.Where(e => e.EffectId == 950).ToList();
                g.CriticalEffects = g.CriticalEffects.Where(e => e.EffectId == 950).ToList();
            }
        return s;
    }

    GradeSortie GradeBuilder(Grade g, List<Brut> normaux, List<Brut> critiques, bool suivreSorts)
    {
        var vusN = new HashSet<(int, int)>();
        var effetsN = Afficher(normaux, vusN, 0, suivreSorts, out var zonesN);
        var effetsC = critiques.Count > 0 ? Afficher(critiques, new HashSet<(int, int)>(), 0, suivreSorts, out _) : new List<EffetSortie>();
        return new GradeSortie
        {
            MinPlayerLevel = g.Niveau,
            ApCost = g.Pa,
            Range = g.PoMax,
            MinRange = g.PoMin,
            CastInLine = g.EnLigne,
            CastInDiagonal = g.EnDiagonale,
            RangeCanBeBoosted = (g.Flags & 64) != 0,
            CriticalHitProbability = g.Critique,
            MaxCastPerTurn = g.LancersTour,
            MaxCastPerTarget = g.LancersCible,
            MaxStack = g.Cumul,
            Effects = effetsN,
            CriticalEffects = effetsC,
            Zone = Zone(zonesN),
        };
    }

    /// <summary>
    /// The lines of one effect list. Traps/glyphs are replaced by what they cast; with <paramref name="suivreSorts"/>
    /// (Sérénade's ultimates) the spells an effect casts are followed too, even from rows the tooltip hides.
    /// </summary>
    List<EffetSortie> Afficher(List<Brut> liste, HashSet<(int, int)> vus, int profondeur, bool suivreSorts, out List<Brut> zones)
    {
        var res = new List<EffetSortie>();
        zones = new List<Brut>();
        foreach (var e in liste)
        {
            bool piege = EffetsPiege.Contains(e.EffectId), lance = suivreSorts && EffetsLanceSort.Contains(e.EffectId);
            if ((piege && e.EstVisible) || lance)
            {
                var cle = (e.DiceNum, e.DiceSide);
                var cible = Grades(e.DiceNum);
                if (profondeur < 6 && !vus.Contains(cle) && e.DiceSide >= 1 && e.DiceSide <= cible.Count)
                {
                    if (piege) pieges++;
                    var suite = new HashSet<(int, int)>(vus) { cle };
                    res.AddRange(Afficher(cible[e.DiceSide - 1].Effets, suite, profondeur + 1, suivreSorts, out var z));
                    zones.AddRange(z);
                    continue;
                }
                if (piege) { piegesIntrouvables += cible.Count == 0 ? 1 : 0; continue; }
            }
            if (!e.EstVisible || piege || EffetsLanceSort.Contains(e.EffectId)) continue;
            var ligne = Ligne(e);
            if (ligne == null) { Compter(ecartes, e.EffectId); continue; }
            res.Add(ligne);
            zones.Add(e);
        }
        return res;
    }

    /// <summary>One tooltip row as a builder effect, or null when it says nothing a player can read.</summary>
    EffetSortie Ligne(Brut e)
    {
        effets.TryGetValue(e.EffectId, out var ef);
        if (ef != null && ef.Characteristic == 38) return null;   // cosmetic
        bool texte = TexteToujours.Contains(e.EffectId);
        if (!texte && (Libelles273.ContainsKey(e.EffectId) || (ef != null && ef.Characteristic != 0) || (ef != null && ef.Category == 2 && Jet(e.EffectId, Libelle(e.EffectId).label))))
        {
            if (!Libelles273.ContainsKey(e.EffectId)) Compter(libellesCalcules, e.EffectId);
            var (label, op) = Libelle(e.EffectId);
            int max = Math.Max(e.DiceNum, e.DiceSide), min = Math.Min(e.DiceNum, e.DiceSide);
            return new EffetSortie
            {
                EffectId = e.EffectId, Label = label, Operator = op,
                Value = e.Value != 0 ? e.Value : null,
                Min = min == 0 ? max : min, Max = max, DiceNum = e.DiceNum, DiceSide = e.DiceSide,
            };
        }
        var phrase = Phrase(e);
        if (string.IsNullOrEmpty(phrase)) return null;
        Compter(lignesTexte, e.EffectId);
        exemplesTexte.TryAdd(e.EffectId, phrase);
        return new EffetSortie { EffectId = e.EffectId, Label = phrase, Operator = "/" };
    }

    /// <summary>
    /// A category-2 effect app.js can simulate: "(dommages|vol|soins &lt;element&gt;)". The others (pushes, pulls, damage
    /// sharing, worst element, % of the caster's HP...) are text lines: app.js would hide a parenthesized label it cannot use.
    /// </summary>
    static bool Jet(int effectId, string label) =>
        Regex.IsMatch(label ?? "", @"^\((dommages|vol|soins) (Neutre|Terre|Feu|Eau|Air)\)$", RegexOptions.IgnoreCase);

    (string label, string op) Libelle(int effectId)
    {
        if (Libelles273.TryGetValue(effectId, out var l)) return l;
        var t = SansBalises(TexteEffet(effectId));
        if (string.IsNullOrEmpty(t)) return ("Effet #" + effectId, null);
        var lib = Regex.Replace(Synchro.SansGabarit(t), @"\s{2,}", " ").Trim().TrimEnd(':').Trim();
        effets.TryGetValue(effectId, out var e);
        if (e != null && e.Category == 2 && !lib.StartsWith("(") && !lib.StartsWith("-")) lib = "(" + lib + ")";
        string op = OperateursForces.TryGetValue(effectId, out var f) ? f
            : e == null ? null : e.BonusType > 0 ? "+" : e.BonusType < 0 ? "-" : lib.StartsWith("-") ? "-" : null;
        if (op == null && e != null && e.Characteristic != 0 && !lib.StartsWith("(")) op = "+";
        return (lib, op);
    }

    string TexteEffet(int effectId) =>
        effets.TryGetValue(effectId, out var e) ? (textes.Get(e.DescriptionId) ?? e.Description ?? "") : "";

    static readonly Regex Balise = new(@"<[^<>]*>", RegexOptions.Compiled);
    static string SansBalises(string s) => string.IsNullOrEmpty(s) ? s : Regex.Replace(Balise.Replace(s, " "), @"[ \t]{2,}", " ").Trim();

    /// <summary>
    /// The client's sentence for one effect row: "#1{~1~2 à }#2" = the dice (a range when the side is above the
    /// number), "#3" = the value (a state's name for 950/951), {~ps}-style markers = plural "s", other {..} blocks dropped.
    /// </summary>
    string Phrase(Brut e)
    {
        var t = TexteEffet(e.EffectId);
        if (string.IsNullOrWhiteSpace(t)) return null;
        if (Regex.IsMatch(t.Trim(), @"^#\d$")) return null;   // a bare spell/monster reference: nothing to read
        bool plage = e.DiceSide > e.DiceNum && e.DiceNum != 0;
        string p1 = e.DiceNum.ToString(CultureInfo.InvariantCulture), p2 = plage ? e.DiceSide.ToString(CultureInfo.InvariantCulture) : "",
               p3 = e.Value.ToString(CultureInfo.InvariantCulture);
        // a single number kept in "value" (786 "Soin sur l'attaquant : #1% des dommages" -> value 100)
        if (e.DiceNum == 0 && e.DiceSide == 0 && e.Value != 0 && !t.Contains("#3")) p1 = e.Value.ToString(CultureInfo.InvariantCulture);
        if (PremierEstMonstre.Contains(e.EffectId)) p1 = NomMonstre(e.DiceNum);
        if (PremierEstSort.Contains(e.EffectId)) p1 = e.DiceNum > 0 ? NomSort(e.DiceNum) : "Ce sort";
        if (e.EffectId == 406) p2 = NomSort(e.Value != 0 ? e.Value : e.DiceSide);
        if (e.EffectId == 950 || e.EffectId == 951 || e.EffectId == 952)
        {
            p3 = nomsEtats.TryGetValue(e.Value, out var n) ? textes.Get(n)?.Trim('{', '}', ' ') : null;
            if (string.IsNullOrEmpty(p3)) return null;   // a technical state without a name: the client shows nothing either
        }
        int quantite = Math.Max(e.DiceNum, e.DiceSide);
        t = Regex.Replace(t, @"\{+~1~2([^{}]*)\}+", m => plage ? m.Groups[1].Value : "");
        t = Regex.Replace(t, @"\{+~p([a-z]*)\}+", m => quantite > 1 ? m.Groups[1].Value : "");
        t = Regex.Replace(t, @"\{+[^{}]*\}+", "");
        t = t.Replace("#1", p1).Replace("#2", p2).Replace("#3", p3);
        t = SansBalises(t);
        t = Regex.Replace(t, @"\s+([%,.])", "$1").Replace("« ", "« ").Trim();
        if (string.IsNullOrEmpty(t) || t.StartsWith("(")) return null;
        if (e.Duration > 0) t += e.Duration == 1 ? " (1 tour)" : $" ({e.Duration} tours)";
        return t;
    }

    string NomMonstre(int id) => nomsMonstres.TryGetValue(id, out var n) && textes.Get(n) is string s && s.Length > 0 ? s : $"monstre {id}";
    string NomSort(int id) => modeles.TryGetValue(id, out var m) && textes.Get(m.nom) is string s && s.Length > 0 ? s : $"sort {id}";

    // ---------- Bellaphone ----------

    /// <summary>
    /// Sérénade casts the ultimate (grade 5) of the active Bellaura: in the builder it gets one grade per Bellaura (its
    /// own cost and range, the effects of that ultimate and of the spells it casts), the shape app.js's Sérénade card
    /// expects (grade n = the Bellaura whose serenadeGrade is n).
    /// </summary>
    SortSortie SerenadeBuilder(SortSortie serenade)
    {
        var propres = Grades(Serenade);
        if (propres.Count == 0) return serenade;
        var lances = propres[0].Effets.Where(e => e.EffectId == 1160).Select(e => e.DiceNum).ToHashSet();
        var manquants = Bellauras.Where(b => !lances.Contains(b.ultime)).Select(b => b.cle).ToList();
        if (manquants.Count > 0) Ligne($"  ATTENTION Sérénade {Serenade} ne lance plus l'ultime de : {string.Join(", ", manquants)} (voir lasource Bellaphone.cs)");
        serenade.Grades.Clear();
        foreach (var b in Bellauras)
        {
            var u = Grades(b.ultime);
            var g = u.Count >= GradeUltime ? u[GradeUltime - 1] : null;
            var gs = GradeBuilder(propres[0], g?.Effets ?? new(), g?.Critiques ?? new(), true);
            serenade.Grades.Add(gs);
        }
        Ligne($"  Sérénade ({Serenade}) : 6 grades = l'ultime de chaque Bellaura");
        return serenade;
    }

    /// <summary>data/bellaphone.json: each Bellaura (its switch spell), what allies / enemies get inside its halo.</summary>
    object BellauraBuilder(SortedSet<int> icones)
    {
        var liste = new List<object>();
        int i = 0;
        foreach (var b in Bellauras)
        {
            i++;
            var sort = Sort(b.changement);
            var entree = Grades(b.entree);
            if (sort == null || entree.Count == 0) { Ligne($"  ATTENTION Bellaura {b.cle} : sort {b.changement} ou entrée {b.entree} introuvable, bellaphone.json non écrit"); return null; }
            icones.Add(sort.IconId);
            var allies = new List<EffetSortie>(); var ennemis = new List<EffetSortie>();
            var alliesTexte = new List<string>(); var ennemisTexte = new List<string>();
            foreach (var e in entree[0].Effets.Where(e => e.EstVisible))
            {
                bool ennemi = e.Masque.Split(',')[0].Trim() == "A";
                var l = Ligne(e);
                if (l == null) continue;
                if (l.Operator == "/") (ennemi ? ennemisTexte : alliesTexte).Add(l.Label);
                else (ennemi ? ennemis : allies).Add(l);
            }
            liste.Add(new BellauraSortie { Key = b.cle, SerenadeGrade = i, Spell = sort, Allies = allies, Enemies = ennemis, AlliesText = alliesTexte, EnemiesText = ennemisTexte });
        }
        Ligne($"  Bellaphone : {liste.Count} Bellaura (sorts de changement {Bellauras[0].changement}-{Bellauras[^1].changement})");
        return new { bellauras = liste };
    }

    // ---------- zone (2.73 SpellZoneInfo: the visible effect with the biggest surface) ----------

    static readonly Dictionary<char, (string icon, string texte)> Formes = new()
    {
        ['-'] = ("diagonal", "diagonale de %1 case{~ps}"),
        ['A'] = ("everyone", "tout le monde"),
        ['a'] = ("everyone", "tout le monde"),
        ['C'] = ("circle", "cercle de %1 case{~ps}"),
        ['D'] = ("checkerboard", "damier de %1 case{~ps}"),
        ['L'] = ("line", "ligne de %1 case{~ps}"),
        ['O'] = ("ring", "anneau de %1 case{~ps}"),
        ['Q'] = ("cross2", "croix de %1 case{~ps} au centre vide"),
        ['T'] = ("line2", "ligne perpendiculaire de %1 case{~ps}"),
        ['U'] = ("alfcircle", "demi-cercle de %1 case{~ps}"),
        ['V'] = ("cone", "cône de %1 case{~ps}"),
        ['X'] = ("cross", "croix de %1 case{~ps}"),
        ['G'] = ("square", "carré de %1 case{~ps}"),
        ['+'] = ("plus", "croix diagonale de %1 case{~ps}"),
        ['*'] = ("star", "étoile de %1 case{~ps}"),
        ['R'] = ("rectangle", "rectangle de %1 par %2 case{~ps}"),
        ['F'] = ("fork", "fourche de %1 case{~ps}"),
    };

    static ZoneSortie Zone(List<Brut> lignes)
    {
        long derniere = 0; char forme = '\0'; int taille = 0, largeur = 0, hauteur = 0, longueur = 0; bool trouve = false;
        foreach (var e in lignes)
        {
            char shape = (char)e.Shape;
            int size, minSize;
            if (shape == 'l') { minSize = e.P1; size = e.P2; }
            else { size = e.P1; minSize = "#+CQRXl".IndexOf(shape) >= 0 ? e.P2 : 0; }
            long surface; int aff = size, w = 0, h = 0, len = 0;
            switch (shape)
            {
                case 'X': aff = size != 0 ? size : (minSize != 0 ? minSize : size); surface = aff * 4L + 1; break;
                case 'T': case 'D': case '*': case '-': case '#': surface = size * 4L + 1; break;
                case 'Q': case '+': aff = size != 0 ? size : 1; surface = aff * 4L + 1; break;
                case 'L': case 'l': case '/': surface = size + 1L; break;
                case 'C': case 'O': surface = (long)Math.Pow(size + 1, 2) + (long)Math.Pow(size, 2); break;
                case 'I': aff = 63; surface = (long)Math.Pow(64, 2) + (long)Math.Pow(63, 2); break;
                case 'V': surface = (long)Math.Pow(size + 1, 2); break;
                case 'W': case 'G': surface = (long)Math.Pow(size * 2 + 1, 2); break;
                case 'U': surface = size * 2L + 1; break;
                case 'R': { int alt = minSize < 1 ? 1 : minSize, sz = size < 1 ? 1 : size; w = 1 + sz * 2; h = 1 + alt; surface = (long)w * h; break; }
                case 'F': len = size + 1; surface = 1 + 3L * len; break;
                case 'A': case 'a': aff = 0; surface = 1; break;
                default: aff = 0; surface = 1; break;
            }
            bool infinie = aff == 63 && shape != 'A' && shape != 'a';
            if (infinie || surface <= derniere) continue;
            derniere = surface; forme = shape; taille = aff; largeur = w; hauteur = h; longueur = len; trouve = true;
        }
        if (!trouve || !Formes.TryGetValue(forme, out var info)) return null;
        string Pluriel(string t, bool singulier) => t.Replace("{~ps}", singulier ? "" : "s");
        string texte = forme switch
        {
            'R' => Pluriel(info.texte.Replace("%1", largeur.ToString()).Replace("%2", hauteur.ToString()), largeur == 1 && hauteur == 1),
            'F' => Pluriel(info.texte.Replace("%1", longueur.ToString()), longueur == 1),
            'L' => Pluriel(info.texte.Replace("%1", (taille + 1).ToString()), taille <= 1),
            _ => Pluriel(info.texte.Replace("%1", taille.ToString()), taille <= 1),
        };
        return new ZoneSortie { Icon = info.icon, Text = texte };
    }

    // ---------- data ----------

    List<Grade> Grades(int sortId)
    {
        if (grades.TryGetValue(sortId, out var l)) return l;
        l = new List<Grade>();
        using (var cmd = cx.CreateCommand())
        {
            cmd.CommandText = "SELECT Grade, MinPlayerLevel, APCost, MinRange, MaxRange, CastInLine, CastInDiagonal, Flags, MaxCastPerTurn, " +
                              "MaxCastPerTarget, MaxStack, CriticalHitProbability, EffectsJson, CriticalEffectsJson FROM SpellLevels WHERE SpellId=$s ORDER BY Grade";
            cmd.Parameters.AddWithValue("$s", sortId);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                var g = new Grade
                {
                    Numero = Int(r, 0), Niveau = Int(r, 1), Pa = Int(r, 2), PoMin = Int(r, 3), PoMax = Int(r, 4),
                    EnLigne = Int(r, 5) != 0, EnDiagonale = Int(r, 6) != 0, Flags = Int(r, 7), LancersTour = Int(r, 8),
                    LancersCible = Int(r, 9), Cumul = Int(r, 10), Critique = Int(r, 11),
                };
                if (!r.IsDBNull(12)) LireEffets(r.GetString(12), g.Effets);
                if (!r.IsDBNull(13)) LireEffets(r.GetString(13), g.Critiques);
                l.Add(g);
            }
        }
        grades[sortId] = l;
        return l;
    }

    static void LireEffets(string json, List<Brut> dans)
    {
        if (string.IsNullOrWhiteSpace(json)) return;
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.ValueKind != JsonValueKind.Array) return;
        foreach (var e in doc.RootElement.EnumerateArray())
        {
            var b = new Brut
            {
                EffectId = IntJ(e, "effectId"), Flags = IntJ(e, "m_flags"), DiceNum = IntJ(e, "diceNum"), DiceSide = IntJ(e, "diceSide"),
                Value = IntJ(e, "value"), Duration = IntJ(e, "duration"), Delai = IntJ(e, "delay"),
                Masque = e.TryGetProperty("targetMask", out var m) && m.ValueKind == JsonValueKind.String ? m.GetString() : "",
                Declencheurs = e.TryGetProperty("triggers", out var t) && t.ValueKind == JsonValueKind.String ? t.GetString() : "",
            };
            if (e.TryGetProperty("zoneDescr", out var z) && z.ValueKind == JsonValueKind.Object)
            {
                int f = IntJ(z, "shape");
                if (f > 0) b.Shape = f;
                b.P1 = IntJ(z, "param1"); b.P2 = IntJ(z, "param2");
            }
            dans.Add(b);
        }
    }

    /// <summary>State names (SpellStateData.nameId): the table the mod serves (ours 9001+ included), else the client's.</summary>
    void ChargerEtats(string content)
    {
        foreach (var bundle in new[] { Path.Combine(o.Ajouts ?? "", "donnees", "SpellStatesDataRoot.bundle"),
                                       Path.Combine(content, "Data", "data_assets_spellstatesdataroot.asset.bundle") })
        {
            if (!File.Exists(bundle)) continue;
            try
            {
                foreach (var kv in Client.LireDataRoot(bundle, "SpellStateData", "nameId"))
                    if (kv.Value.TryGetValue("nameId", out var n) && !nomsEtats.ContainsKey(kv.Key)) nomsEtats[kv.Key] = n;
            }
            catch (Exception ex) { Ligne($"  états illisibles dans {bundle} : {ex.Message}"); }
        }
    }

    void IconesSorts(SortedSet<int> voulues, string dossierAjouts, string bundle)
    {
        string dossier = Path.Combine(o.Sortie, "icons", "spells");
        Directory.CreateDirectory(dossier);
        int ecrites = 0, identiques = 0, ajouts = 0;
        var manquantes = new List<int>();
        using (var ic = new Client.Icones(bundle, Directory.Exists(dossierAjouts) ? dossierAjouts : null, "2x", "spell_sort_"))
            foreach (var id in voulues.Where(x => x > 0))
            {
                if (ic.Source(id) == "ajouts") ajouts++;
                byte[] png;
                try { png = ic.Png(id); }
                catch (Exception ex) { Ligne($"  icône de sort {id} illisible : {ex.Message}"); png = null; }
                if (png == null) { manquantes.Add(id); continue; }
                if (EcrireSiChange(Path.Combine(dossier, id + ".png"), png, false)) ecrites++; else identiques++;
            }
        // icons/spells is shared with the wiki's companion and ultimate pages (2.73 data): nothing is deleted here
        Ligne($"Icônes de sorts (2x) : {voulues.Count} nécessaires, {ecrites} écrites, {identiques} inchangées, {ajouts} venant de nos ajouts, {manquantes.Count} introuvables");
        if (manquantes.Count > 0) Ligne($"  introuvables : {string.Join(", ", manquantes)}");
    }

    // ---------- helpers ----------

    static void Compter(SortedDictionary<int, int> d, int k) => d[k] = d.GetValueOrDefault(k) + 1;

    static int IntJ(JsonElement d, string nom)
    {
        if (!d.TryGetProperty(nom, out var v)) return 0;
        if (v.ValueKind == JsonValueKind.Number) { if (v.TryGetInt32(out var i)) return i; if (v.TryGetInt64(out var l)) return (int)Math.Clamp(l, int.MinValue, int.MaxValue); if (v.TryGetDouble(out var x)) return (int)x; }
        if (v.ValueKind == JsonValueKind.String && int.TryParse(v.GetString(), out var s)) return s;
        return 0;
    }

    static int Int(SqliteDataReader r, int i) => r.IsDBNull(i) ? 0 : (int)Math.Clamp(r.GetInt64(i), int.MinValue, int.MaxValue);

    void Requete(string sql, Action<SqliteDataReader> f)
    {
        using var cmd = cx.CreateCommand();
        cmd.CommandText = sql;
        using var r = cmd.ExecuteReader();
        while (r.Read()) f(r);
    }

    bool EcrireSiChange(string chemin, byte[] contenu, bool dire = true)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(chemin));
        if (File.Exists(chemin) && new FileInfo(chemin).Length == contenu.Length && File.ReadAllBytes(chemin).AsSpan().SequenceEqual(contenu))
        {
            if (dire) Ligne($"{Path.GetFileName(chemin)} : inchangé");
            return false;
        }
        File.WriteAllBytes(chemin, contenu);
        if (dire) Ligne($"{Path.GetFileName(chemin)} : écrit ({contenu.Length / 1024} Ko)");
        return true;
    }

    void Ligne(string s) { Console.WriteLine(s); rap.AppendLine(s); }
    void Detail(string s) { if (!o.Court) Console.WriteLine(s); rap.AppendLine(s); }
}

// ---------- spells.json / bellaphone.json shapes (2.73 exporter) ----------

public sealed class ZoneSortie
{
    [JsonPropertyName("icon")] public string Icon { get; set; }
    [JsonPropertyName("text")] public string Text { get; set; }
}

public sealed class GradeSortie
{
    [JsonPropertyName("minPlayerLevel")] public int MinPlayerLevel { get; set; }
    [JsonPropertyName("apCost")] public int ApCost { get; set; }
    [JsonPropertyName("range")] public int Range { get; set; }
    [JsonPropertyName("minRange")] public int MinRange { get; set; }
    [JsonPropertyName("castInLine")] public bool CastInLine { get; set; }
    [JsonPropertyName("castInDiagonal")] public bool CastInDiagonal { get; set; }
    [JsonPropertyName("rangeCanBeBoosted")] public bool RangeCanBeBoosted { get; set; }
    [JsonPropertyName("criticalHitProbability")] public int CriticalHitProbability { get; set; }
    [JsonPropertyName("maxCastPerTurn")] public int MaxCastPerTurn { get; set; }
    [JsonPropertyName("maxCastPerTarget")] public int MaxCastPerTarget { get; set; }
    [JsonPropertyName("maxStack")] public int MaxStack { get; set; }
    [JsonPropertyName("effects")] public List<EffetSortie> Effects { get; set; } = new();
    [JsonPropertyName("criticalEffects")] public List<EffetSortie> CriticalEffects { get; set; } = new();
    [JsonPropertyName("zone")] public ZoneSortie Zone { get; set; }
}

public sealed class SortSortie
{
    [JsonPropertyName("id")] public int Id { get; set; }
    [JsonPropertyName("name")] public string Name { get; set; }
    [JsonPropertyName("description")] public string Description { get; set; }
    [JsonPropertyName("iconId")] public int IconId { get; set; }
    [JsonPropertyName("obtainLevel")] public int ObtainLevel { get; set; }
    [JsonPropertyName("grades")] public List<GradeSortie> Grades { get; set; } = new();
    [JsonPropertyName("variant")] public SortSortie Variant { get; set; }
    [JsonPropertyName("isPrismatic")] public bool IsPrismatic { get; set; }
}

public sealed class ClasseSortie
{
    [JsonPropertyName("id")] public int Id { get; set; }
    [JsonPropertyName("name")] public string Name { get; set; }
    [JsonPropertyName("spells")] public List<SortSortie> Spells { get; set; } = new();
}

public sealed class BellauraSortie
{
    [JsonPropertyName("key")] public string Key { get; set; }
    [JsonPropertyName("serenadeGrade")] public int SerenadeGrade { get; set; }
    [JsonPropertyName("spell")] public SortSortie Spell { get; set; }
    [JsonPropertyName("allies")] public List<EffetSortie> Allies { get; set; }
    [JsonPropertyName("enemies")] public List<EffetSortie> Enemies { get; set; }
    [JsonPropertyName("alliesText")] public List<string> AlliesText { get; set; }
    [JsonPropertyName("enemiesText")] public List<string> EnemiesText { get; set; }
}
