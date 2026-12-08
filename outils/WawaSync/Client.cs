using AssetsTools.NET;
using AssetsTools.NET.Extra;
using AssetsTools.NET.Texture;

namespace WawaSync;

/// <summary>What only the Dofus 3 client knows: set and type names (data roots) and item icons.</summary>
public static class Client
{
    /// <summary>
    /// Reads every managed reference of class <paramref name="classe"/> in a data-root bundle
    /// (Content/Data/data_assets_&lt;name&gt;dataroot.asset.bundle) and returns id -> field values.
    /// </summary>
    public static Dictionary<long, Dictionary<string, long>> LireDataRoot(string bundle, string classe, params string[] champs)
    {
        var res = new Dictionary<long, Dictionary<string, long>>();
        var am = new AssetsManager();
        try
        {
            var inst = am.LoadAssetsFileFromBundle(am.LoadBundleFile(bundle, true), 0, false);
            foreach (var info in inst.file.GetAssetsOfType(AssetClassID.MonoBehaviour))
            {
                var bf = am.GetBaseField(inst, info);
                if (bf["references"].IsDummy || bf["references"].Value?.AsObject is not ManagedReferencesRegistry reg) continue;
                foreach (var r in reg.references)
                {
                    if (r.data == null || r.type.ClassName != classe) continue;
                    var id = Num(r.data["id"]);
                    if (id == null) continue;
                    var vals = new Dictionary<string, long>();
                    foreach (var c in champs) { var v = Num(r.data[c]); if (v != null) vals[c] = v.Value; }
                    res[id.Value] = vals;
                }
            }
        }
        finally { am.UnloadAll(); }
        return res;
    }

    static long? Num(AssetTypeValueField f)
    {
        if (f == null || f.IsDummy || f.Value == null) return null;
        try { return Convert.ToInt64(f.Value.AsObject); } catch { return null; }
    }

    /// <summary>
    /// Item icons: Picto/Items/item_assets_1x.bundle (64 px) or _2x (128 px), one Texture2D + one Sprite per
    /// icon id, container "assets/.../&lt;iconId&gt;.png". Our own icons (Nos ajouts / WakfuImports) are
    /// one bundle per icon in contenu\pictos\item_&lt;iconId&gt;_&lt;1x|2x&gt;.bundle and win over the client.
    /// </summary>
    public sealed class Icones : IDisposable
    {
        readonly AssetsManager _am = new();
        readonly AssetsFileInstance _inst;
        readonly Dictionary<int, AssetFileInfo> _parId = new();
        readonly string _dossierAjouts, _taille, _prefixeAjout;

        public int NbClient => _parId.Count;

        /// <param name="prefixeAjout">our bundles' name before the id: item_ (items), spell_sort_ (spells, textures
        /// "sort_&lt;id&gt;"), monster_ (monster pictures)</param>
        public Icones(string bundleClient, string dossierAjouts, string taille, string prefixeAjout = "item_")
        {
            _taille = taille;
            _dossierAjouts = dossierAjouts;
            _prefixeAjout = prefixeAjout;
            _inst = _am.LoadAssetsFileFromBundle(_am.LoadBundleFile(bundleClient, true), 0, false);
            foreach (var abInfo in _inst.file.GetAssetsOfType(AssetClassID.AssetBundle))
            {
                var ab = _am.GetBaseField(_inst, abInfo);
                foreach (var c in ab["m_Container.Array"].Children)
                {
                    string chemin = c["first"].AsString;
                    long pid = c["second"]["asset"]["m_PathID"].AsLong;
                    var info = _inst.file.GetAssetInfo(pid);
                    if (info == null || info.TypeId != (int)AssetClassID.Texture2D) continue;
                    if (IdFinal(Path.GetFileNameWithoutExtension(chemin)) is int id) _parId[id] = info;
                }
            }
            if (_parId.Count == 0)
                foreach (var info in _inst.file.GetAssetsOfType(AssetClassID.Texture2D))
                {
                    var bf = _am.GetBaseField(_inst, info);
                    if (IdFinal(bf["m_Name"].AsString) is int id) _parId[id] = info;
                }
        }

        /// <summary>"12135", "sort_12135" -> 12135 (the trailing number of an asset name).</summary>
        static int? IdFinal(string nom)
        {
            var m = System.Text.RegularExpressions.Regex.Match(nom ?? "", @"(\d+)$");
            return m.Success && int.TryParse(m.Groups[1].Value, out var id) ? id : null;
        }

        public string Source(int iconId)
        {
            if (_dossierAjouts != null && File.Exists(CheminAjout(iconId))) return "ajouts";
            return _parId.ContainsKey(iconId) ? "client" : null;
        }

        string CheminAjout(int iconId) => Path.Combine(_dossierAjouts ?? "", $"{_prefixeAjout}{iconId}_{_taille}.bundle");

        /// <summary>PNG bytes of the icon, or null when neither our additions nor the client have it.</summary>
        public byte[] Png(int iconId)
        {
            if (_dossierAjouts != null && File.Exists(CheminAjout(iconId)))
            {
                var am = new AssetsManager();
                try
                {
                    var inst = am.LoadAssetsFileFromBundle(am.LoadBundleFile(CheminAjout(iconId), true), 0, false);
                    AssetFileInfo choisi = null;
                    foreach (var info in inst.file.GetAssetsOfType(AssetClassID.Texture2D))
                    {
                        var bf = am.GetBaseField(inst, info);
                        if (IdFinal(bf["m_Name"].AsString) == iconId) { choisi = info; break; }
                        choisi ??= info;
                    }
                    if (choisi != null) return Decoder(am, inst, choisi);
                }
                finally { am.UnloadAll(); }
            }
            return _parId.TryGetValue(iconId, out var i) ? Decoder(_am, _inst, i) : null;
        }

        static byte[] Decoder(AssetsManager am, AssetsFileInstance inst, AssetFileInfo info)
        {
            var bf = am.GetBaseField(inst, info);
            var tf = TextureFile.ReadTextureFile(bf);
            byte[] bgra = tf.DecodeTextureRaw(tf.FillPictureData(inst), true);
            int w = tf.m_Width, h = tf.m_Height;
            if (bgra == null || bgra.Length < w * h * 4) return null;
            var rgba = new byte[w * h * 4];
            for (int y = 0; y < h; y++)
            {
                int src = (h - 1 - y) * w * 4, dst = y * w * 4;   // Unity rows are bottom-up
                for (int x = 0; x < w; x++, src += 4, dst += 4)
                {
                    rgba[dst] = bgra[src + 2]; rgba[dst + 1] = bgra[src + 1]; rgba[dst + 2] = bgra[src]; rgba[dst + 3] = bgra[src + 3];
                }
            }
            return WawaSync.Png.Encode(rgba, w, h);
        }

        public void Dispose() => _am.UnloadAll();
    }
}
