using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace StudioManagement.Services;

// Farklı servislerin aynı ad, para ve dönem doğrulama kurallarını kullanmasını sağlar.
public static class InputRules
{
    private static readonly CompareInfo Turkish = CultureInfo.GetCultureInfo("tr-TR").CompareInfo;

    public static decimal Money(decimal? value, string field)
    {
        // Geçersiz tutar yuvarlanıp kaydedilmez; iki basamağı aşarsa istek reddedilir.
        if (value is null || value < 0 || value > 1000000 || decimal.Round(value.Value, 2) != value)
            throw new ValidationException($"{field} 0-1000000 arasında, en fazla iki ondalık basamaklı olmalıdır.");
        return value.Value;
    }

    public static string Name(string? value, string field)
    {
        var trimmed = value?.Trim() ?? "";
        if (trimmed.Length < 2 || trimmed.Length > 100)
            throw new ValidationException($"{field} boş olamaz; 2-100 karakter olmalıdır.");
        return trimmed;
    }

    public static string Period(string? period)
    {
        if (period is not { Length: 7 } || !DateOnly.TryParseExact(period + "-01", "yyyy-MM-dd",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
            throw new ValidationException("Dönem yyyy-MM biçiminde olmalıdır; örnek: 2026-12.");
        return period;
    }

    // "LALE SINIFI" ile "lale sınıfı" aynı ad sayılır; İ/i ve I/ı ayrımı Türkçe kurallara göredir.
    public static bool SameName(string a, string b) => Turkish.Compare(a, b, CompareOptions.IgnoreCase) == 0;
}
