using System.ComponentModel.DataAnnotations;
using System.Globalization;
using StudioManagement.DTOs;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

// Haftalık ve aylık raporun tarih aralığını belirler; toplamları repository'nin tek sorgusundan alır.
// Aidat satırları API belleğine veya React'e taşınıp orada toplanmaz; kayıt sayısı artsa da yanıt küçük kalır.
public class ReportService(IStudioRepository repository, StudioClock clock)
{
    public RevenueReportDto GetRevenue(string? range, DateOnly? date)
    {
        var day = date ?? clock.Today;
        if (day.Year is < 2000 or > 2100) throw new ValidationException("Rapor tarihi 2000-2100 arasında olmalıdır.");
        DateOnly start, end;
        switch (range)
        {
            case "week":
                // DayOfWeek Pazar=0 ile başlar; Türkiye'de hafta Pazartesi başlar.
                start = day.AddDays(-(((int)day.DayOfWeek + 6) % 7));
                end = start.AddDays(6);
                break;
            case "month":
                start = new DateOnly(day.Year, day.Month, 1);
                end = start.AddMonths(1).AddDays(-1);
                break;
            default:
                throw new ValidationException("range değeri week veya month olmalıdır.");
        }

        // Bekleyen: aralığın bittiği aya kadar (o ay dahil) ödenmemiş bütün aidatlar.
        var totals = repository.GetRevenueTotals(start, end, end.ToString("yyyy-MM", CultureInfo.InvariantCulture));
        var paidDays = repository.GetDailyCollections(start, end).ToDictionary(x => x.Date, x => x.Amount);
        var daily = Enumerable.Range(0, end.DayNumber - start.DayNumber + 1).Select(start.AddDays)
            .Select(x => new DailyCollectionDto(x, paidDays.GetValueOrDefault(x))).ToArray();
        // Her oturum bir saattir; tahmini ücret = oturum sayısı x saatlik ücret.
        var trainers = repository.GetTrainerWorkloads(start, end)
            .Select(x => new TrainerCostDto(x.TrainerId, x.Name, x.Sessions, x.HourlyFee, x.Sessions * x.HourlyFee)).ToArray();
        return new RevenueReportDto(range, start, end, totals.Collected, totals.CollectedCount,
            totals.Pending, totals.PendingCount, trainers.Sum(x => x.Total), daily, trainers, "TRY");
    }
}
