using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace ExportDocTrackerPlatform.BLL.Services
{
    public static class CanonicalJsonHasher
    {
        public static (string CanonicalJson, string Sha256Hex) HashObject(IDictionary<string, object?> fields)
        {
            var sorted = new SortedDictionary<string, object?>(StringComparer.Ordinal);
            foreach (var kv in fields)
            {
                sorted[kv.Key] = kv.Value;
            }

            var canonicalJson = JsonSerializer.Serialize(sorted, new JsonSerializerOptions
            {
                WriteIndented = false
            });

            var bytes = Encoding.UTF8.GetBytes(canonicalJson);
            var hash = SHA256.HashData(bytes);
            return (canonicalJson, Convert.ToHexStringLower(hash));
        }
    }
}
