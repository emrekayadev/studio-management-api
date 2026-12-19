using System.Security.Cryptography;
using System.Text;

namespace StudioManagement.Services;

// Canlı sitede paneli tek bir ortak parolayla korur. Parola koda yazılmaz; Panel__Password ortam değişkeninden gelir.
public class PanelAccess(string password)
{
    public const string Header = "X-Panel-Key";
    private readonly byte[] expected = Hash(password.Trim());

    // Başlıklar Türkçe harf taşıyamadığı için arayüz parolayı URL biçiminde kodlar; burada geri çözülür.
    // Karşılaştırma sabit sürede yapılır; yanıt süresinden parola tahmin edilemez.
    public bool IsValid(string? candidate)
        => !string.IsNullOrEmpty(candidate) && CryptographicOperations.FixedTimeEquals(Hash(Uri.UnescapeDataString(candidate)), expected);

    private static byte[] Hash(string value) => SHA256.HashData(Encoding.UTF8.GetBytes(value));
}
