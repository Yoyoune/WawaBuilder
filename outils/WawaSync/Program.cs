using System.Text;

namespace WawaSync;

/// <summary>
/// WawaSync: rebuilds WawaBuilder's data/items.json, data/sets.json and item icons (icons/&lt;iconId&gt;.png), then the
/// class and common spells (data/spells.json, data/bellaphone.json, icons/spells/&lt;iconId&gt;.png, see Sorts.cs), from
/// what Jondo actually serves. Read-only on every source; safe while the Jondo server runs.
///
///   WawaSync [--sortie &lt;WawaBuilder folder&gt;] [--jondo &lt;JondoEmu folder&gt;] [--client &lt;Dofus 3 client folder&gt;]
///            [--ajouts &lt;WakfuImports\contenu&gt;] [--taille 1x|2x] [--sans-icones] [--court]
///            [--sans-sorts | --seulement-sorts]
///   WawaSync --wiki [--salles &lt;tsv&gt;] [--essai]   (the dungeon wiki only, see Wiki.cs)
/// </summary>
public static class Program
{
    public static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        Options o;
        try { o = Options.Lire(args); }
        catch (Exception ex) { Console.Error.WriteLine(ex.Message); Options.Aide(); return 2; }
        try
        {
            if (o.Wiki) return new Sorts(o).ExecuterWiki();
            if (o.Avis != null) return new Sorts(o).ExecuterAvis(o.Avis);
            if (o.IconesJeu) return IconesJeu.Executer(o);
            int r = o.SeulementSorts ? 0 : new Synchro(o).Executer();
            if (r == 0 && !o.SansSorts) r = new Sorts(o).Executer();
            return r;
        }
        catch (Exception ex) { Console.Error.WriteLine("ERREUR : " + ex); return 1; }
    }
}

public sealed class Options
{
    public string Sortie = Directory.GetCurrentDirectory();
    public string Jondo = @"D:\Dofus 3\JondoEmu-main\JondoEmu-main";
    public string Client = @"D:\Dofus 3\Client 3.6.10.11";
    public string Ajouts = @"D:\Dofus 3\WakfuImports\contenu";
    /// <summary>Our content sheets (Nos ajouts\donnees: the Wakfu dungeons of the wiki).</summary>
    public string NosAjouts = @"D:\Dofus 3\Nos ajouts";
    public string Taille = "1x";
    public bool Icones = true;
    /// <summary>Console: summary only (the effect tables stay in the report file).</summary>
    public bool Court;
    /// <summary>Equipment only, or spells only.</summary>
    public bool SansSorts, SeulementSorts;
    /// <summary>
    /// --wiki: only the dungeon wiki (data/wiki.json "dungeons" + icons/monsters, see Wiki.cs); --salles: the room
    /// compositions (salles-monstres tsv); --essai: the report only, nothing written in WawaBuilder.
    /// </summary>
    public bool Wiki, Essai, IconesJeu;
    public string Salles;
    /// <summary>--relecture &lt;folder&gt;: one review file per wiki page (old text, monsters, spells, behaviour trees).</summary>
    public string Relecture;

    /// <summary>--avis &lt;folder&gt;: one review file per wanted notice (see Avis.cs).</summary>
    public string Avis;

    public static Options Lire(string[] a)
    {
        var o = new Options();
        for (int i = 0; i < a.Length; i++)
        {
            string Suivant() => i + 1 < a.Length ? a[++i] : throw new ArgumentException("valeur manquante après " + a[i]);
            switch (a[i])
            {
                case "--sortie": o.Sortie = Suivant(); break;
                case "--jondo": o.Jondo = Suivant(); break;
                case "--client": o.Client = Suivant(); break;
                case "--ajouts": o.Ajouts = Suivant(); break;
                case "--nos-ajouts": o.NosAjouts = Suivant(); break;
                case "--taille": o.Taille = Suivant(); if (o.Taille != "1x" && o.Taille != "2x") throw new ArgumentException("--taille 1x ou 2x"); break;
                case "--sans-icones": o.Icones = false; break;
                case "--court": o.Court = true; break;
                case "--sans-sorts": o.SansSorts = true; break;
                case "--seulement-sorts": o.SeulementSorts = true; break;
                case "--wiki": o.Wiki = true; break;
                case "--icones-jeu": o.IconesJeu = true; break;
                case "--salles": o.Salles = Suivant(); break;
                case "--essai": o.Essai = true; break;
                case "--relecture": o.Relecture = Suivant(); break;
                case "--avis": o.Avis = Suivant(); break;
                case "-h": case "--help": case "/?": Aide(); Environment.Exit(0); break;
                default: throw new ArgumentException("option inconnue : " + a[i]);
            }
        }
        if (o.SansSorts && o.SeulementSorts) throw new ArgumentException("--sans-sorts et --seulement-sorts s'excluent");
        o.Sortie = Path.GetFullPath(o.Sortie);
        if (!File.Exists(Path.Combine(o.Sortie, "index.html")))
            throw new ArgumentException("--sortie doit être le dossier de WawaBuilder (index.html introuvable dans " + o.Sortie + ")");
        return o;
    }

    public static void Aide() => Console.WriteLine(
        "WawaSync [--sortie <dossier WawaBuilder>] [--jondo <dossier JondoEmu>] [--client <dossier client Dofus 3>]\n" +
        "         [--ajouts <WakfuImports\\contenu>] [--taille 1x|2x] [--sans-icones] [--court]\n" +
        "         [--sans-sorts | --seulement-sorts]\n" +
        "WawaSync --wiki [--salles <salles-monstres.tsv>] [--essai] [--court] (wiki des donjons seulement)");
}
