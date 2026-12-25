using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Data.Sqlite;

namespace WawaSync;

/// <summary>
/// Jondo -> WawaBuilder. Every item Jondo has whose type belongs to an equipment super type is
/// considered: amulets, weapons (tools included), rings, belts, boots, shields, hats, cloaks,
/// pets/petsmounts/mounts, Dofus/trophies/prysmaradites. Then the user's rules (see RaisonExclusion) remove
/// the sets (with all their pieces) and items listed in outils\WawaSync\exclusions.json, items without any
/// effect and weapons that only deal their hit; sets left without any piece (cosmetic "apparat" sets) go too.
/// Our own items (Nos ajouts, 910001+) are in Jondo's ItemTemplates like the official ones and are kept
/// unless exclusions.json names them.
/// </summary>
public sealed class Synchro
{
    readonly Options o;
    readonly StringBuilder rap = new();

    // Builder slot per item super type: same table as the 2.73 exporter.
    static readonly Dictionary<int, string> EmplacementParSuperType = new()
    {
        {1, "amulette"}, {2, "arme"}, {3, "anneau"}, {4, "ceinture"}, {5, "bottes"},
        {7, "bouclier"}, {10, "coiffe"}, {11, "cape"}, {12, "familier"}, {13, "dofus"},
    };

    sealed record Effet(int Id, int Characteristic, int Category, int BonusType, long DescriptionId, string Description);
    sealed record EffetObjet(int EffectId, int DiceNum, int DiceSide, int Value);

    sealed class Objet
    {
        public int Id, Type, Level, IconId, ItemSetId = -1;
        public long NameId, DescriptionId;
        public string Criteres;
        public List<long> Rids = new();
        public List<int> DropMonsters = new();
        public int? ApCost, MinRange, Range, CritProb, CritBonus, MaxCast;
    }

    sealed record Drop(int MonsterId, double Taux);

    Textes textes;
    Dictionary<int, Effet> effets;

    public Synchro(Options o) { this.o = o; }

    public int Executer()
    {
        var chrono = System.Diagnostics.Stopwatch.StartNew();
        string db = Path.Combine(o.Jondo, "bases", "world.db");
        string datos = Path.Combine(o.Jondo, "datos");
        string setsJson = Path.Combine(datos, "item_sets.json");
        string typesJson = Directory.Exists(datos) ? Directory.GetFiles(datos, "item_types_*.json").OrderBy(f => f, StringComparer.Ordinal).LastOrDefault() : null;
        string content = Path.Combine(o.Client, "Dofus_Data", "StreamingAssets", "Content");
        string frBin = Path.Combine(content, "I18n", "fr.bin");
        string dataDir = Path.Combine(content, "Data");
        string iconesBundle = Path.Combine(content, "Picto", "Items", $"item_assets_{o.Taille}.bundle");
        foreach (var f in new[] { db, setsJson, typesJson, frBin, Path.Combine(dataDir, "data_assets_itemsetsdataroot.asset.bundle") })
            if (f == null || !File.Exists(f)) throw new FileNotFoundException("Fichier source introuvable : " + (f ?? Path.Combine(datos, "item_types_*.json")));

        Ligne($"WawaSync - synchronisation Jondo -> WawaBuilder ({DateTime.Now:yyyy-MM-dd HH:mm})");
        Ligne($"  Jondo  : {o.Jondo}");
        Ligne($"  Client : {o.Client}");
        Ligne($"  Ajouts : {o.Ajouts}");
        Ligne($"  Sortie : {o.Sortie}");

        // ---------- Jondo database (read-only) ----------
        var cs = new SqliteConnectionStringBuilder { DataSource = db, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString();
        var traductions = new Dictionary<long, string>();
        effets = new Dictionary<int, Effet>();
        var effetsObjets = new Dictionary<long, EffetObjet>();
        var objets = new Dictionary<int, Objet>();
        var recettes = new Dictionary<int, List<(int ing, int qte)>>();
        var nomsMonstres = new Dictionary<int, long>();
        var drops = new Dictionary<int, List<Drop>>();
        var sorts = new Dictionary<int, (long nameId, long descId)>();
        using (var cx = new SqliteConnection(cs))
        {
            cx.Open();
            Requete(cx, "SELECT Key, Text FROM Translations", r =>
            {
                if (long.TryParse(r.GetString(0), NumberStyles.Integer, CultureInfo.InvariantCulture, out var k) && !r.IsDBNull(1)) traductions[k] = r.GetString(1);
            });
            Requete(cx, "SELECT Id, Characteristic, Category, BonusType, DescriptionId, Description FROM Effects", r =>
                effets[r.GetInt32(0)] = new Effet(r.GetInt32(0), Int(r, 1), Int(r, 2), Int(r, 3), r.IsDBNull(4) ? 0 : r.GetInt64(4), r.IsDBNull(5) ? null : r.GetString(5)));
            Requete(cx, "SELECT Rid, EffectId, DiceNum, DiceSide, Value FROM ItemEffects", r =>
                effetsObjets[r.GetInt64(0)] = new EffetObjet(Int(r, 1), Int(r, 2), Int(r, 3), Int(r, 4)));
            Requete(cx, "SELECT Id, NameId, Type, Data FROM ItemTemplates", r =>
            {
                var ob = new Objet { Id = r.GetInt32(0), NameId = r.IsDBNull(1) ? 0 : r.GetInt64(1), Type = Int(r, 2) };
                if (!r.IsDBNull(3)) LireDonneesObjet(ob, r.GetString(3));
                objets[ob.Id] = ob;
            });
            Requete(cx, "SELECT ResultId, IngredientId, Quantity FROM RecipeIngredients ORDER BY ResultId, Position", r =>
            {
                int res = r.GetInt32(0);
                if (!recettes.TryGetValue(res, out var l)) recettes[res] = l = new();
                l.Add((r.GetInt32(1), r.GetInt32(2)));
            });
            Requete(cx, "SELECT Id, NameId FROM Monsters", r => nomsMonstres[r.GetInt32(0)] = r.IsDBNull(1) ? 0 : r.GetInt64(1));
            Requete(cx, "SELECT Id, NameId, Data FROM MonsterTemplates", r =>
            {
                int mid = r.GetInt32(0);
                if (!r.IsDBNull(1)) nomsMonstres[mid] = r.GetInt64(1);
                if (!r.IsDBNull(2)) LireDrops(mid, r.GetString(2), drops);
            });
            if (TableExiste(cx, "SpellTemplates"))
                Requete(cx, "SELECT Id, json_extract(Data,'$.nameId'), json_extract(Data,'$.descriptionId') FROM SpellTemplates", r =>
                    sorts[r.GetInt32(0)] = (r.IsDBNull(1) ? 0 : r.GetInt64(1), r.IsDBNull(2) ? 0 : r.GetInt64(2)));
        }
        Ligne($"Jondo : {objets.Count} objets, {effetsObjets.Count} effets d'objets, {effets.Count} effets, {recettes.Count} recettes, {nomsMonstres.Count} monstres, {traductions.Count} textes");

        textes = new Textes(frBin, Path.Combine(o.Ajouts ?? "", "textes_fr.json"), traductions);
        Ligne($"Textes : {textes.NbClient} textes français du client, {textes.NbAjouts} textes de nos ajouts");

        // ---------- item types (Jondo json) + French names (client) ----------
        var types = new Dictionary<int, (int super, string nom)>();
        using (var doc = JsonDocument.Parse(File.ReadAllText(typesJson)))
            foreach (var t in doc.RootElement.GetProperty("types").EnumerateArray())
                types[t.GetProperty("id").GetInt32()] = (t.GetProperty("superTypeId").GetInt32(), t.TryGetProperty("name", out var n) ? n.GetString() : null);
        var typesClient = Client.LireDataRoot(Path.Combine(dataDir, "data_assets_itemtypesdataroot.asset.bundle"), "ItemTypeData", "nameId", "superTypeId");
        string NomType(int id)
        {
            if (typesClient.TryGetValue(id, out var v) && v.TryGetValue("nameId", out var nid)) { var s = textes.Get(nid); if (!string.IsNullOrEmpty(s)) return s; }
            return types.TryGetValue(id, out var t) ? t.nom : null;
        }
        int SuperType(int id) => types.TryGetValue(id, out var t) ? t.super
            : typesClient.TryGetValue(id, out var v) && v.TryGetValue("superTypeId", out var s) ? (int)s : -1;

        // ---------- artefacts legendaires (2026-12-14) : datos\nos_ajouts_artefacts.json (ecrit par Nos ajouts\Installer.ps1),
        // { "emplacements": { "28": [335], "31": [336] } } : case 28 (ancien Compagnon) -> artefactLegendaire1, 31 -> artefactLegendaire2
        var artefacts = new Dictionary<int, string>();
        string artefactsJson = Path.Combine(datos, "nos_ajouts_artefacts.json");
        if (File.Exists(artefactsJson))
            using (var doc = JsonDocument.Parse(File.ReadAllText(artefactsJson)))
                if (doc.RootElement.TryGetProperty("emplacements", out var em))
                    foreach (var p in em.EnumerateObject())
                        foreach (var ty in p.Value.EnumerateArray())
                            artefacts[ty.GetInt32()] = p.Name == "28" ? "artefactLegendaire1" : "artefactLegendaire2";
        Ligne($"Artéfacts légendaires : {artefacts.Count} type(s) d'objet");

        // ---------- equipment ----------
        var sortie = new List<ObjetSortie>();
        var usageEffets = new Dictionary<int, int>();
        var effetsEcartes = new Dictionary<int, int>();
        var typesInconnus = new SortedDictionary<int, int>();
        foreach (var ob in objets.Values.OrderBy(x => x.Id))
        {
            // 2026-12-14 : artefacts legendaires (types a nous, cases 28 et 31 du jeu) : leur emplacement du builder
            bool artefact = artefacts.TryGetValue(ob.Type, out var emplacement);
            if (!artefact)
            {
                int st = SuperType(ob.Type);
                if (st < 0) { typesInconnus[ob.Type] = typesInconnus.GetValueOrDefault(ob.Type) + 1; continue; }
                if (!EmplacementParSuperType.TryGetValue(st, out emplacement)) continue;
            }

            var item = new ObjetSortie
            {
                Id = ob.Id,
                Name = textes.Get(ob.NameId) ?? $"Objet #{ob.Id}",
                Level = ob.Level,
                TypeId = ob.Type,
                TypeName = artefact ? (emplacement == "artefactLegendaire1" ? "Artéfact Légendaire 1" : "Artéfact Légendaire 2") : NomType(ob.Type),
                Slot = emplacement,
                IconId = ob.IconId,
                TwoHanded = false,
                ItemSetId = ob.ItemSetId,
                RawCriteria = ob.Criteres ?? "",
                Conditions = Criteres.Lire(ob.Criteres),
                ApCost = artefact ? null : ob.ApCost, MinRange = artefact ? null : ob.MinRange, WeaponRange = artefact ? null : ob.Range,
                CriticalHitProbability = artefact ? null : ob.CritProb, CriticalHitBonus = artefact ? null : ob.CritBonus, MaxCastPerTurn = artefact ? null : ob.MaxCast,
            };
            foreach (var rid in ob.Rids)
            {
                if (!effetsObjets.TryGetValue(rid, out var e)) continue;
                if (!Affichable(e.EffectId))
                {
                    effetsEcartes[e.EffectId] = effetsEcartes.GetValueOrDefault(e.EffectId) + 1;
                    if (EffetsSort.Contains(e.EffectId) && item.SpecialSpellDescription == null && sorts.TryGetValue(e.DiceNum, out var sp))
                    {
                        var desc = textes.Get(sp.descId);
                        if (!string.IsNullOrEmpty(desc))
                        {
                            item.SpecialSpellName = textes.Get(sp.nameId) ?? "";
                            item.SpecialSpellDescription = DescriptionSort(item.SpecialSpellName, desc);
                        }
                    }
                    continue;
                }
                usageEffets[e.EffectId] = usageEffets.GetValueOrDefault(e.EffectId) + 1;
                item.Effects.Add(EntreeEffet(e));
            }
            if (recettes.TryGetValue(ob.Id, out var ingr))
                foreach (var (ing, qte) in ingr)
                {
                    objets.TryGetValue(ing, out var io);
                    item.Recipe.Add(new IngredientSortie { ItemId = ing, Name = io != null ? textes.Get(io.NameId) ?? $"Objet #{ing}" : $"Objet #{ing}", IconId = io?.IconId ?? 0, Quantity = qte });
                }
            item.Drop = MeilleurDrop(ob, drops, nomsMonstres);
            sortie.Add(item);
        }

        // ---------- sets (Jondo datos/item_sets.json) + French names (client ItemSetsDataRoot) ----------
        var nomsPanos = Client.LireDataRoot(Path.Combine(dataDir, "data_assets_itemsetsdataroot.asset.bundle"), "ItemSetData", "nameId");
        // our sets (Nos ajouts, 9001+) only exist in the table the mod serves to the game (official + ours)
        string panosAjouts = Path.Combine(o.Ajouts ?? "", "donnees", "ItemSetsDataRoot.bundle");
        if (File.Exists(panosAjouts))
        {
            int avant = nomsPanos.Count;
            foreach (var kv in Client.LireDataRoot(panosAjouts, "ItemSetData", "nameId")) nomsPanos[kv.Key] = kv.Value;
            Ligne($"Noms de panoplies : table officielle + table servie par le mod ({nomsPanos.Count - avant} panoplie(s) en plus)");
        }
        var panoplies = new List<PanoplieSortie>();
        using (var doc = JsonDocument.Parse(File.ReadAllText(setsJson)))
            foreach (var p in doc.RootElement.EnumerateObject())
            {
                if (!int.TryParse(p.Name, out var sid)) continue;
                var pano = new PanoplieSortie { Id = sid };
                if (p.Value.TryGetProperty("items", out var its)) foreach (var it in its.EnumerateArray()) pano.ItemIds.Add(it.GetInt32());
                var parNb = new Dictionary<int, List<EffetSortie>>();
                int max = pano.ItemIds.Count;
                if (p.Value.TryGetProperty("bonuses", out var bs))
                    foreach (var palier in bs.EnumerateObject())
                    {
                        if (!int.TryParse(palier.Name, out var nb)) continue;
                        var l = new List<EffetSortie>();
                        foreach (var e in palier.Value.EnumerateArray())
                        {
                            int eid = e[0].GetInt32(), v = e[1].GetInt32();
                            if (!Affichable(eid)) { effetsEcartes[eid] = effetsEcartes.GetValueOrDefault(eid) + 1; continue; }
                            usageEffets[eid] = usageEffets.GetValueOrDefault(eid) + 1;
                            l.Add(new EffetSortie { EffectId = eid, Label = Libelle(eid), Operator = Operateur(eid), Min = v, Max = v, DiceNum = v, DiceSide = 0 });
                        }
                        parNb[nb] = l;
                        max = Math.Max(max, nb);
                    }
                for (int n = 1; n <= max; n++) pano.Bonuses.Add(parNb.TryGetValue(n, out var l2) ? l2 : new List<EffetSortie>());
                pano.Name = nomsPanos.TryGetValue(sid, out var nv) && nv.TryGetValue("nameId", out var nid) ? textes.Get(nid) : null;
                pano.Name ??= $"Panoplie #{sid}";
                panoplies.Add(pano);
            }
        panoplies.Sort((a, b) => a.Id.CompareTo(b.Id));

        // ---------- exclusions (user rules, 2026-12-01 / 2026-12-02) ----------
        ChargerExclusions();
        var nomPano = panoplies.ToDictionary(p => p.Id, p => p.Name);
        var panoParPiece = new Dictionary<int, int>();
        foreach (var p in panoplies.Where(p => panopliesExclues.ContainsKey(p.Id))) foreach (var iid in p.ItemIds) panoParPiece[iid] = p.Id;
        var exclus = new List<(ObjetSortie item, string raison)>();
        sortie = sortie.Where(it =>
        {
            var raison = RaisonExclusion(it, panoParPiece, nomPano);
            if (raison == null) return true;
            exclus.Add((it, raison));
            return false;
        }).ToList();
        var gardes = sortie.ToDictionary(x => x.Id);
        var panosRetirees = new List<(PanoplieSortie pano, string raison)>();
        panoplies = panoplies.Where(p =>
        {
            string raison = panopliesExclues.ContainsKey(p.Id) ? "panoplie retirée (avec toutes ses pièces)"
                : !p.ItemIds.Any(gardes.ContainsKey) ? "aucune pièce équipable dans le builder (panoplie d'apparat ou pièces retirées)"
                : null;
            if (raison != null) panosRetirees.Add((p, raison));
            return raison == null;
        }).ToList();
        int corrigesPano = 0;
        foreach (var p in panoplies)
            foreach (var iid in p.ItemIds)
                // an item listed in a set but whose own itemSetId says otherwise: trust the set file (what Jondo applies)
                if (gardes.TryGetValue(iid, out var ex) && ex.ItemSetId != p.Id) { ex.ItemSetId = p.Id; corrigesPano++; }
        var piecesManquantes = panoplies.Where(p => p.ItemIds.Any(i => !gardes.ContainsKey(i))).ToList();

        // ---------- write ----------
        var json = new JsonSerializerOptions { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
        string dataSortie = Path.Combine(o.Sortie, "data");
        Directory.CreateDirectory(dataSortie);
        EcrireSiChange(Path.Combine(dataSortie, "items.json"), Encoding.UTF8.GetBytes(JsonSerializer.Serialize(sortie, json)));
        EcrireSiChange(Path.Combine(dataSortie, "sets.json"), Encoding.UTF8.GetBytes(JsonSerializer.Serialize(panoplies, json)));

        Ligne("");
        Ligne($"Équipements exportés : {sortie.Count}");
        foreach (var g in sortie.GroupBy(x => x.Slot).OrderBy(g => g.Key)) Ligne($"  {g.Key,-10} {g.Count(),5}");
        Ligne($"  dont nos ajouts (id >= {PremierIdAjouts}) : {sortie.Count(x => x.Id >= PremierIdAjouts)}, dont {sortie.Count(x => x.Id >= PremierIdAjouts && x.Effects.Count == 0 && x.SpecialSpellDescription == null)} encore sans effet");
        Ligne($"  avec recette : {sortie.Count(x => x.Recipe.Count > 0)}, avec drop : {sortie.Count(x => x.Drop != null)}, avec effet spécial (sort) : {sortie.Count(x => x.SpecialSpellDescription != null)}");
        Ligne($"Objets retirés : {exclus.Count}");
        foreach (var g in exclus.GroupBy(x => x.raison.StartsWith("panoplie retirée") ? "pièce d'une panoplie retirée"
                                            : x.raison.StartsWith(ExclusionDemandee) ? ExclusionDemandee : x.raison).OrderByDescending(g => g.Count()))
            Ligne($"  {g.Key} : {g.Count()}");
        Ligne($"Panoplies : {panoplies.Count} gardées, {panosRetirees.Count} retirées (appartenance corrigée d'après item_sets.json : {corrigesPano} objet(s))");
        foreach (var g in panosRetirees.GroupBy(x => x.raison)) Ligne($"  {g.Key} : {g.Count()}");
        if (piecesManquantes.Count > 0) Ligne($"  ATTENTION : {piecesManquantes.Count} panoplie(s) gardée(s) avec des pièces absentes du builder (voir le rapport)");
        if (typesInconnus.Count > 0) Ligne($"Types d'objets inconnus (ignorés) : {string.Join(", ", typesInconnus.Select(kv => $"{kv.Key} x{kv.Value}"))}");

        // ---------- icons ----------
        if (o.Icones) Icones(sortie, Path.Combine(o.Ajouts ?? "", "pictos"), iconesBundle);

        // ---------- effect report ----------
        Detail("");
        Detail("Effets utilisés (id | utilisations | caractéristique | catégorie | bonusType | opérateur | libellé | texte client) :");
        foreach (var kv in usageEffets.OrderBy(k => k.Key))
        {
            effets.TryGetValue(kv.Key, out var e);
            Detail($"  {kv.Key,5} | {kv.Value,5} | {e?.Characteristic,4} | {e?.Category,2} | {e?.BonusType,2} | {Operateur(kv.Key) ?? "",1} | {Libelle(kv.Key)} | {TexteEffet(kv.Key)}");
        }
        Detail("Effets écartés (pas une caractéristique) :");
        foreach (var kv in effetsEcartes.OrderBy(k => k.Key))
        {
            effets.TryGetValue(kv.Key, out var e);
            Detail($"  {kv.Key,5} | {kv.Value,5} | {e?.Characteristic,4} | {e?.Category,2} | {e?.BonusType,2} | {TexteEffet(kv.Key)}");
        }
        Detail($"Objets de nos ajouts (id >= {PremierIdAjouts}) :");
        foreach (var it in sortie.Where(x => x.Id >= PremierIdAjouts)) Detail($"  {it.Id} | {it.Slot,-9} | nv {it.Level,3} | {it.Name} | {it.Effects.Count} effet(s)");
        Detail("Objets retirés (id | emplacement | niveau | nom | raison) :");
        foreach (var (it, raison) in exclus.OrderBy(x => x.raison).ThenBy(x => x.item.Slot).ThenBy(x => x.item.Id))
            Detail($"  {it.Id,6} | {it.Slot,-9} | nv {it.Level,3} | {it.Name} | {raison}");
        Detail("Panoplies retirées (id | nom | raison) :");
        foreach (var (p, raison) in panosRetirees) Detail($"  {p.Id,5} | {p.Name} | {raison}");
        if (piecesManquantes.Count > 0)
        {
            Detail("Panoplies gardées avec des pièces absentes du builder :");
            foreach (var p in piecesManquantes) Detail($"  {p.Id,5} | {p.Name} | absentes : {string.Join(", ", p.ItemIds.Where(i => !gardes.ContainsKey(i)))}");
        }

        Ligne("");
        Ligne($"Terminé en {chrono.Elapsed.TotalSeconds:F1} s.");
        string dossierRapport = Path.Combine(o.Sortie, "outils", "WawaSync", "rapport");
        Directory.CreateDirectory(dossierRapport);
        File.WriteAllText(Path.Combine(dossierRapport, "derniere-synchro.txt"), rap.ToString(), new UTF8Encoding(false));
        Console.WriteLine($"Rapport complet : {Path.Combine(dossierRapport, "derniere-synchro.txt")}");
        return 0;
    }

    // ---------- icons ----------
    void Icones(List<ObjetSortie> sortie, string dossierAjouts, string bundle)
    {
        string dossier = Path.Combine(o.Sortie, "icons");
        Directory.CreateDirectory(dossier);
        var voulues = new SortedSet<int>();
        foreach (var it in sortie)
        {
            if (it.IconId > 0) voulues.Add(it.IconId);
            foreach (var r in it.Recipe) if (r.IconId > 0) voulues.Add(r.IconId);
        }
        int ecrites = 0, identiques = 0, manquantes = 0, ajouts = 0, supprimees = 0;
        var liste = new List<int>();
        using (var ic = new Client.Icones(bundle, Directory.Exists(dossierAjouts) ? dossierAjouts : null, o.Taille))
        {
            foreach (var id in voulues)
            {
                if (ic.Source(id) == "ajouts") ajouts++;
                byte[] png;
                try { png = ic.Png(id); }
                catch (Exception ex) { Ligne($"  icône {id} illisible : {ex.Message}"); png = null; }
                if (png == null) { manquantes++; liste.Add(id); continue; }
                if (EcrireSiChange(Path.Combine(dossier, id + ".png"), png, false)) ecrites++; else identiques++;
            }
        }
        // icons/ top level only holds item icons written here (the interface's own pictures are in subfolders)
        foreach (var f in Directory.GetFiles(dossier, "*.png"))
            if (int.TryParse(Path.GetFileNameWithoutExtension(f), out var id) && !voulues.Contains(id)) { File.Delete(f); supprimees++; }
        Ligne($"Icônes ({o.Taille}) : {voulues.Count} nécessaires, {ecrites} écrites, {identiques} inchangées, {supprimees} supprimées (plus utilisées), {ajouts} venant de nos ajouts, {manquantes} introuvables");
        if (liste.Count > 0) Ligne($"  introuvables : {string.Join(", ", liste.Take(60))}{(liste.Count > 60 ? " ..." : "")}");
    }

    // ---------- exclusions (asked by the user on 2026-12-01 / 2026-12-02) ----------

    /// <summary>Our own items (Nos ajouts, imported from Wakfu, effects not defined yet): never removed by the rules below.</summary>
    const int PremierIdAjouts = 910001;

    /// <summary>
    /// Lists from outils\WawaSync\exclusions.json (id -> reason): "panoplies" = set removed together with ALL its
    /// pieces (class sets, Ankarton, sets marked in red in the Excel...), "objets" = items removed one by one
    /// (GM pets, items marked in red...; applies to our Wakfu items too). ListesExcel --rouges fills it.
    /// </summary>
    Dictionary<int, string> objetsExclus = new(), panopliesExclues = new();
    const string ExclusionDemandee = "retiré à la demande (exclusions.json)";

    void ChargerExclusions()
    {
        string f = Path.Combine(o.Sortie, "outils", "WawaSync", "exclusions.json");
        if (!File.Exists(f)) { Ligne($"ATTENTION : {f} absent, aucune exclusion par id"); return; }
        using var doc = JsonDocument.Parse(File.ReadAllText(f));
        void Lire(string liste, Dictionary<int, string> cible)
        {
            if (!doc.RootElement.TryGetProperty(liste, out var arr) || arr.ValueKind != JsonValueKind.Array) return;
            foreach (var e in arr.EnumerateArray())
                if (e.TryGetProperty("id", out var id) && id.TryGetInt32(out var i))
                    cible[i] = e.TryGetProperty("raison", out var r) && r.ValueKind == JsonValueKind.String ? r.GetString() : "";
        }
        Lire("panoplies", panopliesExclues);
        Lire("objets", objetsExclus);
        Ligne($"Exclusions (exclusions.json) : {panopliesExclues.Count} panoplie(s) avec leurs pièces, {objetsExclus.Count} objet(s)");
    }

    /// <summary>Why an item is left out of the builder, or null to keep it.</summary>
    string RaisonExclusion(ObjetSortie it, Dictionary<int, int> panoParPiece, Dictionary<int, string> nomPano)
    {
        if (objetsExclus.TryGetValue(it.Id, out var demande)) return $"{ExclusionDemandee} : {demande}";
        if (panoParPiece.TryGetValue(it.Id, out var sid)) return $"panoplie retirée : {nomPano.GetValueOrDefault(sid)}";
        if (it.Id >= PremierIdAjouts) return null;
        if (it.SpecialSpellDescription != null) return null;
        if (it.Effects.Count == 0) return "aucun effet";
        // a weapon that only deals its hit (damage/steal/heal rolls, push, AP/MP loss: effect category 2)
        if (it.Slot == "arme" && it.Effects.All(e => effets.TryGetValue(e.EffectId, out var f) && f.Category == 2))
            return "arme sans caractéristique (jets d'arme uniquement)";
        return null;
    }

    // ---------- effects ----------

    // Effects whose dice number is a spell id (spell-trigger effects of Dofus, legendary items...).
    static readonly HashSet<int> EffetsSort = new() { 1175, 1160, 2792, 2794, 792, 793, 1017, 1018 };

    // Labels app.js knows under another wording (2.73 vocabulary: STAT_ORDER, icons, damage simulator).
    static readonly Dictionary<int, string> LibellesForces = new()
    {
        { 101, "(Retrait PA)" },                  // weapon AP loss, must not merge with the "PA" stat
        { 127, "- PM" },                          // weapon MP loss, special-cased by id in app.js
        { 226, "Puissance (pièges)" },            // client: "Puissance Pièges"
        { 2822, "(dommages Meilleur élément)" },  // client: "dommages du meilleur élément"
        { 2824, "(vol meilleur élément)" },
        { 2828, "(vol Meilleur élément)" },       // client: "vol du meilleur élément"
    };

    /// <summary>2.73 rule: a real characteristic (Characteristic != 0, cosmetic group 38 excluded) or a weapon roll (Category 2).</summary>
    bool Affichable(int effectId) =>
        effets.TryGetValue(effectId, out var e) && e.Characteristic != 38 && (e.Characteristic != 0 || e.Category == 2);

    string Operateur(int effectId) =>
        effets.TryGetValue(effectId, out var e) ? e.BonusType > 0 ? "+" : e.BonusType < 0 ? "-" : null : null;

    string TexteEffet(int effectId) =>
        effets.TryGetValue(effectId, out var e) ? (textes.Get(e.DescriptionId) ?? e.Description ?? "") : "";

    string Libelle(int effectId)
    {
        if (LibellesForces.TryGetValue(effectId, out var l)) return l;
        var t = TexteEffet(effectId);
        if (string.IsNullOrEmpty(t)) return "Effet #" + effectId;
        var lib = System.Text.RegularExpressions.Regex.Replace(SansGabarit(t), @"\s{2,}", " ");
        // Weapon hit effects (category 2: damage/steal/heal rolls, push, pull...) are parenthesized like
        // in the 2.73 data ("(dommages Eau)"): app.js uses the "(" to keep them out of the character's stats.
        if (effets.TryGetValue(effectId, out var e) && e.Category == 2 && !lib.StartsWith("(") && !lib.StartsWith("-"))
            lib = "(" + lib + ")";
        return lib;
    }

    static readonly System.Text.RegularExpressions.Regex BaliseTmp = new(@"</?[a-zA-Z][^<>]*>", System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>
    /// Dofus 3 spell descriptions are TextMeshPro rich text that repeat the spell name:
    /// "Bénédiction des Dofus :\n• ... &lt;sprite name="eau"&gt; 400 Chance". app.js already writes
    /// "name : description", so the repeated name and the tags are removed.
    /// </summary>
    internal static string DescriptionSort(string nom, string desc)
    {
        desc = BaliseTmp.Replace(Sorts.SansLiens(desc.Replace("\r", "")), "");
        desc = System.Text.RegularExpressions.Regex.Replace(desc, @"[ \t]{2,}", " ");
        if (!string.IsNullOrEmpty(nom))
        {
            var t = desc.TrimStart();
            if (t.StartsWith(nom, StringComparison.OrdinalIgnoreCase))
            {
                var reste = t[nom.Length..].TrimStart(' ', ' ');
                if (reste.StartsWith(":")) desc = reste[1..];
            }
        }
        return desc.Trim();
    }

    /// <summary>"#1{{~1~2 à }}#2 Vitalité" -> "Vitalité" (2.73 StripDescriptionTemplate).</summary>
    internal static string SansGabarit(string text)
    {
        var sb = new StringBuilder();
        int depth = 0;
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (c == '{') { depth++; continue; }
            if (c == '}') { depth--; continue; }
            if (depth > 0) continue;
            if (c == '#' && i + 1 < text.Length && char.IsDigit(text[i + 1])) { i++; continue; }
            sb.Append(c);
        }
        var r = sb.ToString().Trim();
        return r.Length > 0 ? r : text;
    }

    EffetSortie EntreeEffet(EffetObjet e)
    {
        // diceNum/diceSide = min/max; a 0 side means a flat value (2.73 DecodeItemEffects).
        int max = Math.Max(e.DiceNum, e.DiceSide), min = Math.Min(e.DiceNum, e.DiceSide);
        return new EffetSortie
        {
            EffectId = e.EffectId,
            Label = Libelle(e.EffectId),
            Operator = Operateur(e.EffectId),
            Value = e.Value != 0 ? e.Value : null,
            Min = min == 0 ? max : min,
            Max = max,
            DiceNum = e.DiceNum,
            DiceSide = e.DiceSide,
        };
    }

    // ---------- item / monster data ----------
    static void LireDonneesObjet(Objet ob, string data)
    {
        using var doc = JsonDocument.Parse(data);
        var d = doc.RootElement;
        ob.Level = IntJ(d, "level") ?? 0;
        ob.IconId = IntJ(d, "iconId") ?? 0;
        ob.ItemSetId = IntJ(d, "itemSetId") ?? -1;
        ob.DescriptionId = IntJ(d, "descriptionId") ?? 0;
        ob.Criteres = d.TryGetProperty("criterions", out var c) && c.ValueKind == JsonValueKind.String ? c.GetString() : "";
        if (Tableau(d, "possibleEffects") is JsonElement pe)
            foreach (var e in pe.EnumerateArray())
                if (e.TryGetProperty("rid", out var rid) && rid.TryGetInt64(out var r)) ob.Rids.Add(r);
        if (Tableau(d, "dropMonsterIds") is JsonElement dm)
            foreach (var m in dm.EnumerateArray()) if (m.TryGetInt32(out var mi)) ob.DropMonsters.Add(mi);
        if (d.TryGetProperty("apCost", out _))
        {
            ob.ApCost = IntJ(d, "apCost"); ob.MinRange = IntJ(d, "minRange"); ob.Range = IntJ(d, "range");
            ob.CritProb = IntJ(d, "criticalHitProbability"); ob.CritBonus = IntJ(d, "criticalHitBonus"); ob.MaxCast = IntJ(d, "maxCastPerTurn");
        }
    }

    static void LireDrops(int monsterId, string data, Dictionary<int, List<Drop>> drops)
    {
        if (data.IndexOf("\"drops\"", StringComparison.Ordinal) < 0) return;
        using var doc = JsonDocument.Parse(data);
        if (Tableau(doc.RootElement, "drops") is not JsonElement arr) return;
        foreach (var d in arr.EnumerateArray())
        {
            int? obj = IntJ(d, "objectId");
            if (obj == null) continue;
            // rows copied with a template (our monsters 60001+ are clones of 406) keep the template's monsterId: skip them
            int? proprio = IntJ(d, "monsterId");
            if (proprio != null && proprio != monsterId) continue;
            double taux = d.TryGetProperty("percentDropForGrade1", out var p) && p.TryGetDouble(out var pd) ? pd : 0;
            if (!drops.TryGetValue(obj.Value, out var l)) drops[obj.Value] = l = new();
            l.Add(new Drop(monsterId, taux));
        }
    }

    DropSortie MeilleurDrop(Objet ob, Dictionary<int, List<Drop>> drops, Dictionary<int, long> nomsMonstres)
    {
        if (!drops.TryGetValue(ob.Id, out var l) || l.Count == 0) return null;
        // the item's own dropMonsterIds first (what the encyclopedia shows), then the best rate
        var choix = l.OrderByDescending(d => ob.DropMonsters.Contains(d.MonsterId)).ThenByDescending(d => d.Taux).ThenBy(d => d.MonsterId).First();
        string nom = nomsMonstres.TryGetValue(choix.MonsterId, out var nid) ? textes.Get(nid) : null;
        return new DropSortie { MonsterId = choix.MonsterId, MonsterName = nom ?? $"Monstre #{choix.MonsterId}", Rate = Math.Round(choix.Taux, 3), Stasis = false };
    }

    // ---------- helpers ----------
    static JsonElement? Tableau(JsonElement d, string nom)
    {
        if (!d.TryGetProperty(nom, out var v)) return null;
        if (v.ValueKind == JsonValueKind.Array) return v;
        if (v.ValueKind == JsonValueKind.Object && v.TryGetProperty("Array", out var a) && a.ValueKind == JsonValueKind.Array) return a;
        return null;
    }

    static int? IntJ(JsonElement d, string nom)
    {
        if (!d.TryGetProperty(nom, out var v)) return null;
        if (v.ValueKind == JsonValueKind.Number) { if (v.TryGetInt32(out var i)) return i; if (v.TryGetInt64(out var l)) return (int)Math.Clamp(l, int.MinValue, int.MaxValue); if (v.TryGetDouble(out var x)) return (int)x; }
        if (v.ValueKind == JsonValueKind.String && int.TryParse(v.GetString(), out var s)) return s;
        if (v.ValueKind == JsonValueKind.True) return 1;
        if (v.ValueKind == JsonValueKind.False) return 0;
        return null;
    }

    static int Int(SqliteDataReader r, int i) => r.IsDBNull(i) ? 0 : (int)Math.Clamp(r.GetInt64(i), int.MinValue, int.MaxValue);

    static void Requete(SqliteConnection cx, string sql, Action<SqliteDataReader> f)
    {
        using var cmd = cx.CreateCommand();
        cmd.CommandText = sql;
        using var r = cmd.ExecuteReader();
        while (r.Read()) f(r);
    }

    static bool TableExiste(SqliteConnection cx, string nom)
    {
        using var cmd = cx.CreateCommand();
        cmd.CommandText = "SELECT 1 FROM sqlite_master WHERE type='table' AND name=$n";
        cmd.Parameters.AddWithValue("$n", nom);
        return cmd.ExecuteScalar() != null;
    }

    bool EcrireSiChange(string chemin, byte[] contenu, bool dire = true)
    {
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
