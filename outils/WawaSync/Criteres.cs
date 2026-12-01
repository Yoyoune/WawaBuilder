using System.Text;

namespace WawaSync;

/// <summary>
/// Readable form of an item's condition string ("criterions"), same rules as the 2.73 builder's
/// exporter (CriteriaFormatter): tokens split on &amp; and |, commas only split inside parentheses,
/// unknown codes kept as they are. The builder checks CA/CC/CS/CI/CW/CV/CM/CP and PO itself.
/// </summary>
public static class Criteres
{
    static readonly Dictionary<string, string> Libelles = new()
    {
        {"PL", "Niveau"}, {"PG", "Classe"}, {"Ps", "Alignement"}, {"Pa", "Niveau d'alignement"},
        {"PK", "Kamas"}, {"PS", "Sexe"}, {"PJ", "Métier"}, {"Pj", "Métier"}, {"Pr", "Spécialisation"},
        {"PO", "Objet possédé"}, {"POQ", "Quantité d'objet possédé"}, {"PW", "Poids"}, {"PR", "Marié"},
        {"HT", "Titre possédé"}, {"Ot", "Titre possédé"}, {"HO", "Ornement possédé"},
        {"PP", "Rang PvP"}, {"Pp", "Rang PvP"},
        {"CA", "Agilité"}, {"CC", "Chance"}, {"CS", "Force"}, {"CI", "Intelligence"}, {"CW", "Sagesse"},
        {"CV", "Vitalité"}, {"CL", "Points de vie"}, {"CM", "PM"}, {"CP", "PA"},
        {"Ct", "Esquive tacle"}, {"CT", "Retrait tacle"},
        {"Ca", "Agilité (de base)"}, {"Cc", "Chance (de base)"}, {"Cs", "Force (de base)"},
        {"Ci", "Intelligence (de base)"}, {"Cw", "Sagesse (de base)"}, {"Cv", "Vitalité (de base)"},
        {"OA", "Haut fait requis"}, {"Po", "Zone requise"}, {"PX", "Droits d'administration"},
        {"PU", "Ossements"}, {"Pk", "Bonus de panoplie"}, {"PE", "Émoticône requise"},
        {"Pg", "Cadeau requis"}, {"Pb", "Liste d'amis"}, {"Px", "Droits de guilde"}, {"Py", "Niveau de guilde"},
        {"Pw", "Guilde valide"}, {"Mp", "Carte requise"}, {"MK", "Personnages sur la carte"}, {"SG", "Mois"},
        {"PN", "Nom du personnage"}, {"Of", "Famille de monture"}, {"Qa", "Quête active"},
        {"Qf", "Quête terminée"}, {"Qo", "Objectif de quête"}, {"Pe", "Compte premium"}, {"Pq", "Rang"},
        {"Qc", "Quête activable"}, {"Pf", "Monture"}, {"SI", "Serveur"}, {"Pi", "Compétence"},
        {"PI", "Compétence"}, {"Os", "Pack de smileys"}, {"PA", "Pierre d'âme"}, {"Sc", "Critère statique"},
        {"PB", "Sous-zone requise"}, {"PZ", "Abonnement requis"}, {"OV", "Durée d'abonnement"},
        {"Pz", "Zone d'abonnement"}, {"BI", "Objet inutilisable"},
    };

    static readonly char[] Operateurs = { '>', '<', '=', '!', '~' };

    public static List<ConditionSortie> Lire(string criteres)
    {
        var res = new List<ConditionSortie>();
        if (string.IsNullOrWhiteSpace(criteres) || criteres == "null") return res;
        foreach (var jeton in Decouper(criteres))
        {
            int i = jeton.IndexOfAny(Operateurs);
            if (i <= 0) { res.Add(new ConditionSortie { Code = jeton, Label = jeton, Operator = "", Value = "" }); continue; }
            string code = jeton[..i];
            res.Add(new ConditionSortie
            {
                Code = code,
                Label = Libelles.TryGetValue(code, out var l) ? l : code,
                Operator = jeton[i].ToString(),
                Value = jeton[(i + 1)..],
            });
        }
        return res;
    }

    static IEnumerable<string> Decouper(string s)
    {
        var cur = new StringBuilder();
        int depth = 0;
        foreach (var c in s)
        {
            if (c == '(') { depth++; continue; }
            if (c == ')') { depth--; continue; }
            if (c == '&' || c == '|' || (c == ',' && depth > 0))
            {
                if (cur.Length > 0) yield return cur.ToString();
                cur.Clear();
            }
            else cur.Append(c);
        }
        if (cur.Length > 0) yield return cur.ToString();
    }
}
