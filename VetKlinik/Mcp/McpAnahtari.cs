using System.Security.Cryptography;
using System.Text;

namespace VetKlinik.Mcp
{
    // MCP anahtari uretme ve ozetleme
    public static class McpAnahtari
    {
        // ornek: vk_3fA9...  (32 byte rastgele = tahmin edilemez)
        public static string Olustur()
        {
            byte[] rastgele = RandomNumberGenerator.GetBytes(32);
            string metin = Convert.ToBase64String(rastgele)
                .Replace('+', '-')
                .Replace('/', '_')
                .TrimEnd('=');
            return "vk_" + metin;
        }

        // veritabaninda anahtarin kendisi degil SHA-256 ozeti tutuluyor
        public static string Ozetle(string anahtar)
        {
            byte[] ozet = SHA256.HashData(Encoding.UTF8.GetBytes(anahtar));
            return Convert.ToHexString(ozet);
        }
    }
}
