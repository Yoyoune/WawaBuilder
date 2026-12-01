using System.Buffers.Binary;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace WawaSync;

/// <summary>
/// French texts. Official ids come from the Dofus 3 client (Content/I18n/fr.bin: byte 0 version,
/// bytes 1-2 language tag, int32 count at 3, then count x (int32 key, int32 offset) sorted by key,
/// each string = 7-bit varint length + UTF-8). Our own ids (900000001+, "Nos ajouts") are not in
/// fr.bin: they come from WakfuImports\contenu\textes_fr.json (what the mod shows in game), then
/// from Jondo's Translations table, which otherwise holds the Spanish dump.
/// </summary>
public sealed class Textes
{
    readonly byte[] _fr;
    readonly int _count;
    readonly Dictionary<long, string> _ajouts = new();
    readonly Dictionary<long, string> _jondo;

    public int NbClient => _count;
    public int NbAjouts => _ajouts.Count;

    public Textes(string frBin, string textesAjouts, Dictionary<long, string> traductionsJondo)
    {
        _fr = File.ReadAllBytes(frBin);
        _count = BinaryPrimitives.ReadInt32LittleEndian(_fr.AsSpan(3, 4));
        if (_count <= 0 || 7L + _count * 8L > _fr.Length) throw new InvalidDataException(frBin + " n'est pas une table de textes valide");
        if (textesAjouts != null && File.Exists(textesAjouts))
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(textesAjouts));
            foreach (var p in doc.RootElement.EnumerateObject())
                if (long.TryParse(p.Name, out var k) && p.Value.ValueKind == JsonValueKind.String) _ajouts[k] = p.Value.GetString();
        }
        _jondo = traductionsJondo ?? new();
    }

    /// <summary>Text for an id, or null. Order: fr.bin, our French texts, Jondo (Spanish).</summary>
    public string Get(long id)
    {
        if (id <= 0) return null;
        if (id <= int.MaxValue)
        {
            var s = Client((int)id);
            if (!string.IsNullOrEmpty(s)) return Nettoyer(s);
        }
        if (_ajouts.TryGetValue(id, out var a) && !string.IsNullOrEmpty(a)) return Nettoyer(a);
        if (_jondo.TryGetValue(id, out var j) && !string.IsNullOrEmpty(j)) return Nettoyer(j);
        return null;
    }

    string Client(int key)
    {
        int lo = 0, hi = _count - 1;
        while (lo <= hi)
        {
            int mid = lo + ((hi - lo) >> 1);
            int at = 7 + mid * 8;
            int k = BinaryPrimitives.ReadInt32LittleEndian(_fr.AsSpan(at, 4));
            if (k == key)
            {
                int off = BinaryPrimitives.ReadInt32LittleEndian(_fr.AsSpan(at + 4, 4));
                int len = 0, shift = 0;
                while (off < _fr.Length)
                {
                    byte b = _fr[off++];
                    len |= (b & 0x7F) << shift;
                    if ((b & 0x80) == 0) break;
                    shift += 7;
                    if (shift > 28) return null;
                }
                return off + len <= _fr.Length ? Encoding.UTF8.GetString(_fr, off, len) : null;
            }
            if (k < key) lo = mid + 1; else hi = mid - 1;
        }
        return null;
    }

    // {spell,24510,1::<font color="#ebc304">Téléfrag</font>} -> Téléfrag (clickable links of the client)
    static readonly Regex LienSort = new(@"\{(?:spell|item|monster|chatmonster|chatitem|chatachievement|map|subArea|area|quest|achievement),[^{}]*?::(?:<font[^>]*>)?([^{}<]*)(?:</font>)?\}", RegexOptions.Compiled);

    public static string Nettoyer(string s)
    {
        if (string.IsNullOrEmpty(s)) return s;
        if (s.IndexOf('{') >= 0) s = LienSort.Replace(s, "$1");
        return s.Trim();
    }
}
