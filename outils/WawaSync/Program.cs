using System.Text;

namespace WawaSync;

/// <summary>
/// WawaSync: rebuilds WawaBuilder's data/items.json, data/sets.json and item icons (icons/&lt;iconId&gt;.png)
/// from what Jondo actually serves. Read-only on every source; safe while the Jondo server runs.
///
///   WawaSync [--sortie &lt;WawaBuilder folder&gt;] [--jondo &lt;JondoEmu folder&gt;] [--client &lt;Dofus 3 client folder&gt;]
///            [--ajouts &lt;WakfuImports\contenu&gt;] [--taille 1x|2x] [--sans-icones] [--court]
/// </summary>
public static class Program
{
    public static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        Options o;
        try { o = Options.Lire(args); }
        catch (Exception ex) { Console.Error.WriteLine(ex.Message); Options.Aide(); return 2; }
        try { return new Synchro(o).Executer(); }
        catch (Exception ex) { Console.Error.WriteLine("ERREUR : " + ex); return 1; }
    }
}

public sealed class Options
{
    public string Sortie = Directory.GetCurrentDirectory();
    public string Jondo = @"D:\Dofus 3\JondoEmu-main\JondoEmu-main";
    public string Client = @"D:\Dofus 3\Client 3.6.10.11";
    public string Ajouts = @"D:\Dofus 3\WakfuImports\contenu";
    public string Taille = "1x";
    public bool Icones = true;
    /// <summary>Console: summary only (the effect tables stay in the report file).</summary>
    public bool Court;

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
                case "--taille": o.Taille = Suivant(); if (o.Taille != "1x" && o.Taille != "2x") throw new ArgumentException("--taille 1x ou 2x"); break;
                case "--sans-icones": o.Icones = false; break;
                case "--court": o.Court = true; break;
                case "-h": case "--help": case "/?": Aide(); Environment.Exit(0); break;
                default: throw new ArgumentException("option inconnue : " + a[i]);
            }
        }
        o.Sortie = Path.GetFullPath(o.Sortie);
        if (!File.Exists(Path.Combine(o.Sortie, "index.html")))
            throw new ArgumentException("--sortie doit être le dossier de WawaBuilder (index.html introuvable dans " + o.Sortie + ")");
        return o;
    }

    public static void Aide() => Console.WriteLine(
        "WawaSync [--sortie <dossier WawaBuilder>] [--jondo <dossier JondoEmu>] [--client <dossier client Dofus 3>]\n" +
        "         [--ajouts <WakfuImports\\contenu>] [--taille 1x|2x] [--sans-icones] [--court]");
}
