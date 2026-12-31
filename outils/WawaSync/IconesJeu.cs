using System.Text.Encodings.Web;
using System.Text.Json;
using AssetsTools.NET.Extra;
using AssetsTools.NET.Texture;
using Microsoft.Data.Sqlite;

namespace WawaSync;

/// <summary>
/// --icones-jeu: the game's own small icons, asked by the user on 2026-12-31 (« utiliser les icones tels qu'ils sont dans le jeu, comme ça
/// on a la correspondance directe »).
///  - icons/effets/&lt;key&gt;.png: the 100 pictures the client writes inside its texts (TextMeshPro sprite asset of spriteassets_assets_2x);
///  - data/icones.json « effets »: effect id -> key, as the client itself pairs them (EffectData.textIconReferenceId ->
///    TextIconReferencesDataRoot.referenceKey). app.js pairs the statistics' names with the same keys (STAT_ICON_KEYS);
///  - icons/ressources/&lt;item id&gt;.png: the resources the pet exchange NPCs ask for (data/drops.json).
/// Read-only on the client and on Jondo; to run again only if the client or the exchanges change.
/// </summary>
public static class IconesJeu
{
    public static int Executer(Options o)
    {
        string content = Path.Combine(o.Client, "Dofus_Data", "StreamingAssets", "Content"), aa = Path.Combine(o.Client, "Dofus_Data", "StreamingAssets", "aa", "StandaloneWindows64");
        var images = Atlas(Path.Combine(aa, "spriteassets_assets_2x.bundle"));
        var cles = Cles(Path.Combine(content, "Data", "data_assets_texticonreferencesdataroot.asset.bundle"));
        var effets = Client.LireDataRoot(Path.Combine(content, "Data", "data_assets_effectsdataroot.asset.bundle"), "EffectData", "textIconReferenceId");
        var table = new SortedDictionary<long, string>();
        var sansImage = new SortedSet<string>();
        foreach (var (id, v) in effets)
        {
            if (!v.TryGetValue("textIconReferenceId", out long i) || i == 0 || !cles.TryGetValue(i, out string cle)) continue;
            if (images.ContainsKey(cle)) table[id] = cle; else sansImage.Add(cle);
        }
        string dossier = Path.Combine(o.Sortie, "icons", "effets"); Directory.CreateDirectory(dossier);
        foreach (var (cle, png) in images) File.WriteAllBytes(Path.Combine(dossier, cle + ".png"), png);
        File.WriteAllText(Path.Combine(o.Sortie, "data", "icones.json"),
            JsonSerializer.Serialize(new { effets = table.ToDictionary(x => x.Key.ToString(), x => x.Value) }, new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
        Console.WriteLine($"Icônes de texte du client : {images.Count} images, {table.Count} effets reliés" + (sansImage.Count > 0 ? $" ; sans image dans le client : {string.Join(", ", sansImage)}" : ""));

        var ressources = new SortedSet<int>();
        using (var d = JsonDocument.Parse(File.ReadAllText(Path.Combine(o.Sortie, "data", "drops.json"))))
            foreach (var objet in d.RootElement.GetProperty("objets").EnumerateObject())
                foreach (var s in objet.Value.EnumerateArray().Where(s => s.TryGetProperty("s", out var t) && t.GetString() == "echange"))
                    foreach (var x in s.GetProperty("x").EnumerateArray()) ressources.Add(x[0].GetInt32());
        dossier = Path.Combine(o.Sortie, "icons", "ressources"); Directory.CreateDirectory(dossier);
        int faites = 0; var manques = new List<int>();
        using var ic = new Client.Icones(Path.Combine(content, "Picto", "Items", "item_assets_1x.bundle"), Path.Combine(o.Ajouts, "pictos"), "1x");
        using var cx = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = Path.Combine(o.Jondo, "bases", "world.db"), Mode = SqliteOpenMode.ReadOnly }.ToString());
        cx.Open();
        foreach (int id in ressources)
        {
            using var cmd = cx.CreateCommand(); cmd.CommandText = "SELECT json_extract(Data,'$.iconId') FROM ItemTemplates WHERE Id=$i"; cmd.Parameters.AddWithValue("$i", id);
            var png = cmd.ExecuteScalar() is long icone ? ic.Png((int)icone) : null;
            if (png == null) { manques.Add(id); continue; }
            File.WriteAllBytes(Path.Combine(dossier, id + ".png"), png); faites++;
        }
        Console.WriteLine($"Ressources d'échange : {faites} icônes" + (manques.Count > 0 ? $" ; introuvables : {string.Join(", ", manques)}" : ""));
        return manques.Count > 0 ? 1 : 0;
    }

    /// <summary>The sprites of the TextMeshPro sprite asset, cut out of its atlas, by name.</summary>
    static SortedDictionary<string, byte[]> Atlas(string bundle)
    {
        var r = new SortedDictionary<string, byte[]>(StringComparer.Ordinal);
        var am = new AssetsManager();
        try
        {
            var inst = am.LoadAssetsFileFromBundle(am.LoadBundleFile(bundle, true), 0, false);
            foreach (var info in inst.file.GetAssetsOfType(AssetClassID.MonoBehaviour))
            {
                var bf = am.GetBaseField(inst, info);
                if (bf["m_SpriteCharacterTable"].IsDummy) continue;
                var tf = TextureFile.ReadTextureFile(am.GetBaseField(inst, inst.file.GetAssetInfo(bf["m_SpriteAtlasTexture"]["m_PathID"].AsLong)));
                byte[] bgra = tf.DecodeTextureRaw(tf.FillPictureData(inst), true);
                var glyphes = bf["m_SpriteGlyphTable"]["Array"].Children.ToDictionary(g => g["m_Index"].AsUInt, g => g["m_GlyphRect"]);
                foreach (var c in bf["m_SpriteCharacterTable"]["Array"].Children)
                {
                    var z = glyphes[c["m_GlyphIndex"].AsUInt]; int x0 = z["m_X"].AsInt, y0 = z["m_Y"].AsInt, w = z["m_Width"].AsInt, h = z["m_Height"].AsInt;
                    var rgba = new byte[w * h * 4];
                    for (int y = 0; y < h; y++)
                        for (int x = 0; x < w; x++)
                        {
                            int src = ((y0 + h - 1 - y) * tf.m_Width + x0 + x) * 4, dst = (y * w + x) * 4;   // Unity rows are bottom-up, like the glyph's rectangle
                            rgba[dst] = bgra[src + 2]; rgba[dst + 1] = bgra[src + 1]; rgba[dst + 2] = bgra[src]; rgba[dst + 3] = bgra[src + 3];
                        }
                    r[c["m_Name"].AsString] = Png.Encode(rgba, w, h);
                }
            }
        }
        finally { am.UnloadAll(); }
        return r;
    }

    static Dictionary<long, string> Cles(string bundle)
    {
        var r = new Dictionary<long, string>();
        var am = new AssetsManager();
        try
        {
            var inst = am.LoadAssetsFileFromBundle(am.LoadBundleFile(bundle, true), 0, false);
            foreach (var info in inst.file.GetAssetsOfType(AssetClassID.MonoBehaviour))
            {
                var bf = am.GetBaseField(inst, info);
                // the records carry no id of their own: the root's table pairs ids and references
                var ids = bf["objectsById"]["m_keys"]["Array"].Children.Select(k => Convert.ToInt64(k.Value.AsObject)).ToList();
                var refs = bf["objectsById"]["m_values"]["Array"].Children.Select(v => v["rid"].AsLong).ToList();
                if (bf["references"].Value?.AsObject is not AssetsTools.NET.ManagedReferencesRegistry reg) continue;
                var noms = reg.references.Where(x => x.data != null).ToDictionary(x => x.rid, x => x.data["referenceKey"].AsString);
                for (int i = 0; i < ids.Count; i++) if (noms.TryGetValue(refs[i], out string n)) r[ids[i]] = n;
            }
        }
        finally { am.UnloadAll(); }
        return r;
    }
}
