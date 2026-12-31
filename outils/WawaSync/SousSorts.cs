using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace WawaSync;

/// <summary>
/// The hits a card does not show by itself (asked by the user on 2026-12-31: « Tous les effets de dégats passant par des sous-spells
/// doivent être marqués »). The tooltip of a spell only names its own rows: what it makes another spell do (a poison that grows, a
/// flask, a turret, a bomb, the traps of an ultimate...) was missing from the damage preview.
///
/// Each card's rows are followed through every spell they cast (EffetsLanceSort, EffetsPiege), hidden rows included, and each hit, steal
/// or heal found is written in the grade's "subEffects" with a note that says when it happens. The notes and the special cases are in
/// sous-sorts.json, beside this file; THE VALUES ALWAYS COME FROM JONDO, grade by grade:
///  - "regles": by sub-spell; the first rule that fits gives the note (or says to ignore it). A hit without any rule is still written,
///    under the name of its spell, and named in the report: it needs a rule;
///  - "ajouts": spells that only Jondo's or our own server code launches (traps of Piège ultime, explosion of a bomb...), which no row links;
///  - "etats": the states that are only the grade of a passive spell, so the character's level decides which line applies.
/// A summon that hits with its own characteristics carries them ("summon"): app.js computes with them and not with the player's.
/// </summary>
public sealed partial class Sorts
{
    sealed class RegleSousSort
    {
        public int[] Sorts { get; set; }
        public int[] Cartes { get; set; }
        public int[] Grades { get; set; }
        /// <summary>Regular expressions on the row's own mask, and on the masks of the whole way to it.</summary>
        public string Masque { get; set; }
        public string Chemin { get; set; }
        public string Note { get; set; }
        public bool Ignorer { get; set; }
        /// <summary>True: only the rows of the card itself that its tooltip hides.</summary>
        public bool Direct { get; set; }
        /// <summary>Written even when the card already shows the same roll: it is one more hit.</summary>
        public bool EnPlus { get; set; }
        /// <summary>"max": of all the rolls this rule takes, only the highest one.</summary>
        public string Garder { get; set; }
        /// <summary>Percentage applied to the final amount (a combo, a hit reduced by half).</summary>
        public int? Mult { get; set; }
        /// <summary>The summon that hits, with its own characteristics; 0 = the F of the way's masks.</summary>
        public int? Invocation { get; set; }
        public Dictionary<string, int[]> Etats { get; set; }
    }

    sealed class AjoutSousSort
    {
        public int[] Cartes { get; set; }
        public int Sort { get; set; }
        /// <summary>The grade of the spell launched; absent = the card's.</summary>
        public int? Grade { get; set; }
        /// <summary>Added to the card's grade: a Bombe Résiliente begins at the grade 2 of its bomb.</summary>
        public int Decale { get; set; }
        public string[] Notes { get; set; }
        public int? Mult { get; set; }
        /// <summary>Damage by grade when only the code knows it (Gisement radioactif: per point spent).</summary>
        public int[] Des { get; set; }
    }

    sealed class TableSousSorts
    {
        public Dictionary<string, int[]> Etats { get; set; } = new();
        public List<RegleSousSort> Regles { get; set; } = new();
        /// <summary>The attacks of the summons: only what must be ignored or said otherwise.</summary>
        public List<RegleSousSort> Attaques { get; set; } = new();
        public List<AjoutSousSort> Ajouts { get; set; } = new();
        /// <summary>Cards whose hits never land together on one target (a zone's rings, a state's two versions...) for a reason no mask says.</summary>
        public HashSet<int> SansTotal { get; set; } = new();
        /// <summary>Summons whose attacks are not theirs to show (a bomb hits with its owner's characteristics: see "ajouts").</summary>
        public HashSet<int> InvocationsIgnorees { get; set; } = new();
        /// <summary>Summons that hit with the player's own sheet (our server code copies it on them).</summary>
        public HashSet<int> InvocationsDuJoueur { get; set; } = new();
    }

    TableSousSorts tableSousSorts;
    readonly SortedSet<string> sousSortsSansRegle = new(), cartesMuettes = new();
    readonly HashSet<object> reglesServies = new();
    int sousSortsEcrits, cartesAvecSousSorts;

    static bool EstJet(string label) => Regex.IsMatch(label ?? "", @"^\((dommages|vol|soins)\b");

    TableSousSorts LireSousSorts()
    {
        string f = new[] { Path.Combine(AppContext.BaseDirectory, "sous-sorts.json"), Path.Combine(o.Sortie, "outils", "WawaSync", "sous-sorts.json") }.FirstOrDefault(File.Exists);
        if (f == null) throw new FileNotFoundException("sous-sorts.json introuvable (il se copie à côté de WawaSync.exe à la compilation)");
        return JsonSerializer.Deserialize<TableSousSorts>(File.ReadAllText(f), new JsonSerializerOptions { PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
    }

    /// <summary>One hit found behind a card: the row, the spell it belongs to (0 = the card's own), and the way that leads to it.</summary>
    sealed record CoupTrouve(int Sort, int Grade, Brut Ligne, List<Brut> Chemin)
    {
        public string Masques => string.Join(" ", Chemin.Select(x => x.Masque)) + " " + Ligne.Masque;
        /// <summary>A hit that waits for something (a blow received, a turn that begins) comes out without the critical of the cast.</summary>
        public bool Declenche => Chemin.Any(x => (x.Declencheurs ?? "I") is not ("I" or ""));
    }

    void SousEffets(SortSortie s)
    {
        if (s == null) return;
        tableSousSorts ??= LireSousSorts();
        var gs = Grades(s.Id);
        for (int i = 0; i < s.Grades.Count; i++)
        {
            var g = s.Grades[i];
            int niveauMax = i + 1 < s.Grades.Count ? s.Grades[i + 1].MinPlayerLevel - 1 : 200;
            var dedans = new List<SousEffetSortie>();
            var montres = g.Effects.Where(e => EstJet(e.Label)).Select(e => (e.Label, e.Min, e.Max)).ToHashSet();
            var normaux = Trouver(s.Id, i + 1, false);
            var critiques = gs[i].Critiques.Count > 0 ? Trouver(s.Id, i + 1, true) : null;
            var maxima = new Dictionary<RegleSousSort, SousEffetSortie>();
            foreach (var c in normaux)
            {
                var e = c.Ligne;
                var (label, op) = Libelle(e.EffectId);
                int max = Math.Max(e.DiceNum, e.DiceSide), min = Math.Min(e.DiceNum, e.DiceSide); if (min == 0) min = max;
                if (max == 0) continue;
                bool direct = c.Chemin.Count == 0;
                var regle = tableSousSorts.Regles.FirstOrDefault(r => r.Direct == direct && (r.Sorts == null || r.Sorts.Contains(c.Sort)) && (r.Cartes == null || r.Cartes.Contains(s.Id)) &&
                    (r.Grades == null || r.Grades.Contains(c.Grade)) && (r.Masque == null || Regex.IsMatch(e.Masque, r.Masque)) && (r.Chemin == null || Regex.IsMatch(c.Masques, r.Chemin)));
                if (regle != null) reglesServies.Add(regle);
                if (regle?.Ignorer == true) continue;
                if (regle?.EnPlus != true && montres.Contains((label, min, max))) continue;
                if (regle == null) sousSortsSansRegle.Add($"{s.Id} {s.Name} (grade {i + 1}) : {c.Sort} {NomSort(c.Sort)} grade {c.Grade}, {min}-{max} {label} <{c.Masques.Trim()}>");

                // the character levels at which the line applies: those of the grade, cut by the states that are a passive's grade
                var (de, a, rangInvocation) = Niveaux(c.Masques, regle, g.MinPlayerLevel, niveauMax);
                if (de > a) continue;

                var ligne = new SousEffetSortie
                {
                    EffectId = e.EffectId, Label = label, Operator = op, Min = min, Max = max,
                    Note = NoteDe(regle?.Note, c), Mult = regle?.Mult, Triggered = c.Declenche ? true : null,
                    LevelMin = de > g.MinPlayerLevel ? de : null, LevelMax = a < niveauMax ? a : null,
                };
                if (regle?.Invocation is int inv) ligne.Summon = InvocationDe(inv > 0 ? inv : int.Parse(Regex.Match(c.Masques, @"F(\d+)(?!.*F\d)").Groups[1].Value), rangInvocation);
                if (critiques != null && !c.Declenche)
                {
                    var k = critiques.FirstOrDefault(x => x.Sort == c.Sort && x.Ligne.EffectId == e.EffectId && x.Masques == c.Masques && x.Ligne.Shape == e.Shape);
                    if (k != null)
                    {
                        int kmax = Math.Max(k.Ligne.DiceNum, k.Ligne.DiceSide), kmin = Math.Min(k.Ligne.DiceNum, k.Ligne.DiceSide); if (kmin == 0) kmin = kmax;
                        if (kmin != min || kmax != max) { ligne.CritMin = kmin; ligne.CritMax = kmax; }
                        critiques.Remove(k);
                    }
                }
                if (regle?.Garder == "max")
                {
                    if (maxima.TryGetValue(regle, out var deja)) { if (deja.Max >= max) continue; dedans.Remove(deja); }
                    maxima[regle] = ligne;
                }
                Ajouter(dedans, ligne);
            }
            foreach (var aj in tableSousSorts.Ajouts.Where(x => x.Cartes.Contains(s.Id)))
            {
                reglesServies.Add(aj);
                var cible = Grades(aj.Sort); int n = Math.Clamp(aj.Grade ?? i + 1 + aj.Decale, 1, Math.Max(1, cible.Count));
                if (cible.Count == 0) { Ligne($"  ATTENTION sous-sorts.json : le sort {aj.Sort} ({s.Name}) n'existe pas"); continue; }
                var jets = cible[n - 1].Effets.Where(e => EstJet(Libelle(e.EffectId).label) && Math.Max(e.DiceNum, e.DiceSide) > 0).ToList();
                for (int k = 0; k < jets.Count; k++)
                {
                    if (k >= aj.Notes.Length || aj.Notes[k] == null) continue;   // a row for the allies, or the same hit written twice
                    var e = jets[k]; var (label, op) = Libelle(e.EffectId);
                    int max = Math.Max(e.DiceNum, e.DiceSide), min = Math.Min(e.DiceNum, e.DiceSide); if (min == 0) min = max;
                    if (aj.Des != null) min = max = aj.Des[Math.Min(i, aj.Des.Length - 1)];
                    Ajouter(dedans, new SousEffetSortie { EffectId = e.EffectId, Label = label, Operator = op, Min = min, Max = max, Note = aj.Notes[k], Mult = aj.Mult, Triggered = true });
                }
            }
            AttaquesDesInvocations(s, gs[i], g.MinPlayerLevel, niveauMax, dedans);
            for (int k = dedans.Count - 1; k > 0; k--)   // two levels in a row with the same roll are one line
            {
                var y = dedans[k]; var x = dedans.Take(k).FirstOrDefault(z => z.LevelMax is int m && m + 1 == y.LevelMin && z.Label == y.Label && z.Min == y.Min && z.Max == y.Max && z.Note == y.Note && z.Mult == y.Mult);
                if (x != null) { x.LevelMax = y.LevelMax; dedans.RemoveAt(k); }
            }
            if (dedans.Count > 0) { g.SubEffects = dedans; sousSortsEcrits += dedans.Count; }
        }
        if (s.Grades.Any(g => g.SubEffects != null)) cartesAvecSousSorts++;
        else if (!s.Grades.Any(g => g.Effects.Any(e => EstJet(e.Label))) && Regex.IsMatch(s.Description ?? "", @"[Oo]ccasionne|[Vv]ole de la vie|[Ss]oigne")) cartesMuettes.Add($"{s.Id} {s.Name} : {s.Description.Replace("\n", " / ")}");
    }

    /// <summary>What the summons of a card do with their own spells: « Harponneuse : Espadon », with the summon's characteristics.</summary>
    void AttaquesDesInvocations(SortSortie s, Grade grade, int niveauMin, int niveauMax, List<SousEffetSortie> dedans)
    {
        var vues = new HashSet<int>();
        foreach (var inv in grade.Effets.Where(e => EffetsInvocation.Contains(e.EffectId)))
        {
            int monstre = inv.DiceNum, rang = Math.Max(1, inv.DiceSide);
            if (tableSousSorts.InvocationsIgnorees.Contains(monstre) || !vues.Add(monstre)) continue;
            foreach (var (sort, n) in SortsDuMonstre(monstre, rang))
            {
                int id = sousSortsDeLaLignee.GetValueOrDefault(sort, sort); var gs = Grades(id);
                if (gs.Count == 0) continue;
                int num = Math.Clamp(n, 1, gs.Count); var g = gs[num - 1];
                List<CoupTrouve> Coups(bool critique) => (critique ? g.Critiques : g.Effets).Where(e => e.EstVisible && EstJet(Libelle(e.EffectId).label)).Select(e => new CoupTrouve(0, num, e, new()))
                    .Concat(Trouver(id, num, critique)).ToList();
                var critiques = g.Critiques.Count > 0 ? Coups(true) : new();
                foreach (var c in Coups(false))
                {
                    var e = c.Ligne; var (label, op) = Libelle(e.EffectId);
                    int max = Math.Max(e.DiceNum, e.DiceSide), min = Math.Min(e.DiceNum, e.DiceSide); if (min == 0) min = max;
                    if (max <= 1) continue;
                    var regle = tableSousSorts.Attaques.FirstOrDefault(r => (r.Cartes == null || r.Cartes.Contains(s.Id)) && (r.Sorts == null || r.Sorts.Contains(id)) && (r.Masque == null || Regex.IsMatch(e.Masque, r.Masque)) && (r.Chemin == null || Regex.IsMatch(c.Masques, r.Chemin)));
                    if (regle != null) reglesServies.Add(regle);
                    if (auditAlternatives) Detail($"  ATTAQUE {s.Id} {s.Name} : {monstre} {NomMonstre(monstre)} : {id} {NomSort(id)} grade {num} : {min}-{max} {label} <{c.Masques.Trim()}>");
                    if (regle?.Ignorer == true) continue;
                    var (de, a, _) = Niveaux(c.Masques, regle, niveauMin, niveauMax);
                    if (de > a) continue;
                    var ligne = new SousEffetSortie
                    {
                        EffectId = e.EffectId, Label = label, Operator = op, Min = min, Max = max, Mult = regle?.Mult, Triggered = critiques.Count == 0 ? true : null,
                        Note = $"{NomMonstre(monstre)} : {(regle?.Note ?? "{sort}").Replace("{sort}", NomSort(id))}", Summon = tableSousSorts.InvocationsDuJoueur.Contains(monstre) ? null : InvocationDe(monstre, rang), Own = true,
                        LevelMin = de > niveauMin ? de : null, LevelMax = a < niveauMax ? a : null,
                    };
                    var k = critiques.FirstOrDefault(x => x.Ligne.EffectId == e.EffectId && x.Masques == c.Masques && x.Ligne.Shape == e.Shape);
                    if (k != null)
                    {
                        int kmax = Math.Max(k.Ligne.DiceNum, k.Ligne.DiceSide), kmin = Math.Min(k.Ligne.DiceNum, k.Ligne.DiceSide); if (kmin == 0) kmin = kmax;
                        if (kmin != min || kmax != max) { ligne.CritMin = kmin; ligne.CritMax = kmax; }
                        critiques.Remove(k);
                    }
                    if (dedans.Any(y => y.Summon != null && y.Own != true && y.Label == label && y.Min == min && y.Max == max)) continue;   // a rule already says when it comes
                    Ajouter(dedans, ligne);
                }
            }
        }
    }

    static readonly HashSet<int> EffetsInvocation = new() { 181, 405, 1011, 1097, 1189, 2796 };

    /// <summary>The spells of a monster and the grade it casts them at ("spellGrades": one « grade,level » per grade of the monster).</summary>
    List<(int, int)> SortsDuMonstre(int monstre, int rang)
    {
        var r = new List<(int, int)>();
        Requete($"SELECT Data FROM MonsterTemplates WHERE Id={monstre}", l =>
        {
            using var d = JsonDocument.Parse(l.GetString(0));
            JsonElement[] Liste(string nom) => d.RootElement.TryGetProperty(nom, out var x) && x.TryGetProperty("Array", out var y) ? y.EnumerateArray().ToArray() : new JsonElement[0];
            var sorts = Liste("spells"); var rangs = Liste("spellGrades");
            for (int i = 0; i < sorts.Length; i++)
            {
                var liste = i < rangs.Length ? (rangs[i].GetString() ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries) : new string[0];
                r.Add((sorts[i].GetInt32(), liste.Length > 0 && int.TryParse(liste[Math.Clamp(rang, 1, liste.Length) - 1].Split(',')[0], out int n) ? n : 1));
            }
            // the spell it is born with ("startingSpellId", the Id of a SpellLevels row): a Synchro's explosion, what a turret does by itself
            var grades = Liste("grades");
            if (grades.Length > 0 && IntJ(grades[Math.Clamp(rang, 1, grades.Length) - 1], "startingSpellId") is int depart and > 0)
                Requete($"SELECT SpellId, Grade FROM SpellLevels WHERE Id={depart}", x => { if (!r.Any(y => y.Item1 == x.GetInt32(0))) r.Add((x.GetInt32(0), x.GetInt32(1))); });
        });
        return r;
    }

    /// <summary>The character levels a hit applies at: those of the card's grade, cut by the states that are only the grade of a passive.</summary>
    (int de, int a, int rang) Niveaux(string masques, RegleSousSort regle, int de, int a)
    {
        int rang = 0;
        foreach (Match m in Regex.Matches(masques, @"(?<![A-Za-z0-9])\*?E(\d+)"))
        {
            if (!(regle?.Etats?.TryGetValue(m.Groups[1].Value, out var palier) == true || tableSousSorts.Etats.TryGetValue(m.Groups[1].Value, out palier))) continue;
            var passif = Grades(palier[0]); int n = palier[1];
            if (n > passif.Count) return (999, 0, n);
            rang = n;
            de = Math.Max(de, passif[n - 1].Niveau); a = Math.Min(a, n < passif.Count ? passif[n].Niveau - 1 : 200);
        }
        return (de, a, rang);
    }

    static void Ajouter(List<SousEffetSortie> l, SousEffetSortie x)
    {
        if (!l.Any(y => y.Label == x.Label && y.Min == x.Min && y.Max == x.Max && y.Note == x.Note && y.LevelMin == x.LevelMin && y.LevelMax == x.LevelMax && y.Mult == x.Mult)) l.Add(x);
    }

    /// <summary>« {sort} » = the name of the spell that hits, « {monstre} » = the one of the summon named by the way's masks.</summary>
    string NoteDe(string note, CoupTrouve c)
    {
        if (note == null) return c.Sort == 0 ? "Selon les effets actifs" : NomSort(c.Sort);
        if (note.Contains("{monstre}")) note = note.Replace("{monstre}", textes.Get(nomsMonstres.GetValueOrDefault(int.Parse(Regex.Match(c.Masques, @"F(\d+)(?!.*F\d)").Groups[1].Value))) ?? "Invocation");
        return note.Replace("{sort}", NomSort(c.Sort));
    }

    List<CoupTrouve> Trouver(int carte, int grade, bool critique)
    {
        var r = new List<CoupTrouve>();
        void Suivre(int id, int g, List<Brut> chemin, HashSet<(int, int)> vus)
        {
            var gs = Grades(id);
            if (gs.Count == 0 || chemin.Count > 14) return;
            var de = gs[Math.Clamp(g, 1, gs.Count) - 1];
            foreach (var e in critique && de.Critiques.Count > 0 ? de.Critiques : de.Effets)
            {
                bool piege = EffetsPiege.Contains(e.EffectId);
                if (piege || EffetsLanceSort.Contains(e.EffectId))
                {
                    if (piege && e.EstVisible && chemin.Count == 0) continue;   // Afficher already shows what this trap or glyph casts
                    var cle = (sousSortsDeLaLignee.GetValueOrDefault(e.DiceNum, e.DiceNum), e.DiceSide);
                    if (vus.Contains(cle)) continue;
                    Suivre(cle.Item1, e.DiceSide, new List<Brut>(chemin) { e }, new HashSet<(int, int)>(vus) { cle });
                }
                else if (EstJet(Libelle(e.EffectId).label) && (chemin.Count > 0 || !e.EstVisible)) r.Add(new CoupTrouve(chemin.Count == 0 ? 0 : id, g, e, chemin));
            }
        }
        Suivre(carte, grade, new(), new() { (carte, grade) });
        return r;
    }

    // ---------- lines of a card that never add up ----------

    /// <summary>Two rows that cannot hit the same target of the same cast: one asks for a state (or a share of life, a monster) the other forbids,
    /// or one is for the enemies and the other for the allies. app.js keeps them out of the total.</summary>
    static bool SExcluent(Brut a, Brut b)
    {
        if (a.AuHasard && b.AuHasard && a.Groupe == b.Groupe) return true;
        string[] x = (a.Masque ?? "").Split(','), y = (b.Masque ?? "").Split(',');
        static string Inverse(string t)
        {
            var m = Regex.Match(t, @"^(\*?)([EeVvFf])(\d+)$");
            return m.Success ? m.Groups[1].Value + (char.IsUpper(m.Groups[2].Value[0]) ? m.Groups[2].Value.ToLowerInvariant() : m.Groups[2].Value.ToUpperInvariant()) + m.Groups[3].Value : null;
        }
        if (x.Select(Inverse).Any(t => t != null && y.Contains(t))) return true;
        // « F » in a list = one of these monsters: two different lists have no target in common
        var fx = x.Where(t => Regex.IsMatch(t, @"^F\d+$")).ToArray(); var fy = y.Where(t => Regex.IsMatch(t, @"^F\d+$")).ToArray();
        if (fx.Length > 0 && fy.Length > 0 && !fx.Intersect(fy).Any()) return true;
        bool Ennemis(string[] m) => m.Contains("A") || m.Contains("J") || m.Contains("L") || m.Contains("M"); bool Allies(string[] m) => m.Contains("a") || m.Contains("g") || m.Contains("C") || m.Contains("c");
        return Ennemis(x) && !Allies(x) && Allies(y) && !Ennemis(y) || Ennemis(y) && !Allies(y) && Allies(x) && !Ennemis(x);
    }

    static readonly bool auditAlternatives = Environment.GetEnvironmentVariable("WAWA_AUDIT") is { Length: > 0 };
    readonly List<string> alternatives = new();

    void MarquerLesAlternatives(int carte, List<EffetSortie> lignes, List<Brut> brutes)
    {
        tableSousSorts ??= LireSousSorts();
        bool Compte(EffetSortie e) => Regex.IsMatch(e.Label ?? "", @"^\((dommages|vol)\b");
        for (int i = 0; i < lignes.Count; i++)
            for (int j = i + 1; j < lignes.Count; j++)
                if (Compte(lignes[i]) && Compte(lignes[j]) && (tableSousSorts.SansTotal.Contains(carte) || SExcluent(brutes[i], brutes[j]))) lignes[i].Alternative = lignes[j].Alternative = true;
        if (auditAlternatives && lignes.Any(x => x.Alternative == true)) alternatives.Add(string.Join(" ; ", lignes.Select((x, i) => (x, i)).Where(t => Compte(t.x)).Select(t => $"{(t.x.Alternative == true ? "ALT " : "")}{t.x.Min}-{t.x.Max} {t.x.Label} <{brutes[t.i].Masque}|{(char)brutes[t.i].Shape}{brutes[t.i].P1}>")));
    }

    // ---------- summons ----------

    readonly Dictionary<(int, int), InvocationSortie> invocations = new();

    /// <summary>What a summon hits with (Jondo's Summons.cs): the grade's characteristic grown by a hundredth of the summoner's level, its bonus,
    /// three fifths of its best bonus damage as power; an Osamodas' creature (race 199) also takes its share of the summoner's own.</summary>
    InvocationSortie InvocationDe(int monstre, int grade)
    {
        if (invocations.TryGetValue((monstre, grade), out var deja)) return deja;
        InvocationSortie r = null;
        Requete($"SELECT Data FROM MonsterTemplates WHERE Id={monstre}", l =>
        {
            using var d = JsonDocument.Parse(l.GetString(0));
            var grades = d.RootElement.GetProperty("grades").GetProperty("Array").EnumerateArray().ToList();
            var g = grades[(grade > 0 ? Math.Min(grade, grades.Count) : grades.Count) - 1]; var b = g.GetProperty("bonusCharacteristics");
            int[] Lire(JsonElement x, params string[] noms) => noms.Select(n => IntJ(x, n)).ToArray();
            var degats = Lire(b, "bonusEarthDamage", "bonusFireDamage", "bonusWaterDamage", "bonusAirDamage");
            r = new InvocationSortie
            {
                Base = Lire(g, "strength", "intelligence", "chance", "agility"), Bonus = Lire(b, "strength", "intelligence", "chance", "agility"),
                Power = degats.Max() * 3 / 5,
            };
            if (IntJ(d.RootElement, "race") == 199) { r.Share = IntJ(d.RootElement, "summonCost") switch { <= 0 => 0, 1 => 50, 2 => 75, _ => 100 }; r.ElementShare = degats; }
        });
        return invocations[(monstre, grade)] = r;
    }

    void RapportSousSorts()
    {
        Ligne($"Dégâts des sous-sorts : {sousSortsEcrits} lignes sur {cartesAvecSousSorts} sorts ({invocations.Count} invocations avec leurs propres caractéristiques)");
        if (sousSortsSansRegle.Count > 0) { Ligne($"  ATTENTION {sousSortsSansRegle.Count} sans règle dans sous-sorts.json :"); foreach (var x in sousSortsSansRegle) Detail("    " + x); }
        if (cartesMuettes.Count > 0) { Detail($"  {cartesMuettes.Count} sorts dont le texte parle de dommages, de vie volée ou de soins, sans aucune valeur sur leur carte :"); foreach (var x in cartesMuettes) Detail("    " + x); }
        foreach (var r in tableSousSorts.Regles.Concat(tableSousSorts.Attaques).Where(r => !reglesServies.Contains(r))) Detail($"  règle inutile de sous-sorts.json : {string.Join(",", r.Sorts ?? r.Cartes ?? new int[0])} {r.Masque} {r.Note}");
        foreach (var r in tableSousSorts.Ajouts.Where(r => !reglesServies.Contains(r))) Detail($"  ajout inutile de sous-sorts.json : {r.Sort} sur {string.Join(",", r.Cartes)}");
    }
}

public sealed class SousEffetSortie
{
    [JsonPropertyName("effectId")] public int EffectId { get; set; }
    [JsonPropertyName("label")] public string Label { get; set; }
    [JsonPropertyName("operator")] public string Operator { get; set; }
    [JsonPropertyName("min")] public int Min { get; set; }
    [JsonPropertyName("max")] public int Max { get; set; }
    [JsonPropertyName("critMin")] public int? CritMin { get; set; }
    [JsonPropertyName("critMax")] public int? CritMax { get; set; }
    [JsonPropertyName("note")] public string Note { get; set; }
    [JsonPropertyName("levelMin")] public int? LevelMin { get; set; }
    [JsonPropertyName("levelMax")] public int? LevelMax { get; set; }
    [JsonPropertyName("mult")] public int? Mult { get; set; }
    [JsonPropertyName("triggered")] public bool? Triggered { get; set; }
    [JsonPropertyName("summon")] public InvocationSortie Summon { get; set; }
    /// <summary>An attack of the summon itself, in its own turn.</summary>
    [JsonPropertyName("own")] public bool? Own { get; set; }
}

/// <summary>Characteristics in the order Terre (Force), Feu (Intelligence), Eau (Chance), Air (Agilité).</summary>
public sealed class InvocationSortie
{
    [JsonPropertyName("base")] public int[] Base { get; set; }
    [JsonPropertyName("bonus")] public int[] Bonus { get; set; }
    [JsonPropertyName("power")] public int Power { get; set; }
    [JsonPropertyName("share")] public int? Share { get; set; }
    [JsonPropertyName("elementShare")] public int[] ElementShare { get; set; }
}
