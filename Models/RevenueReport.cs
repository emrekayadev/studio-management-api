namespace StudioManagement.Models;

// Rapor sorgularının veritabanından dönen, önceden toplanmış satırları.
public record RevenueTotals(decimal Collected, int CollectedCount, decimal Pending, int PendingCount);
public record DailyCollection(DateOnly Date, decimal Amount);
public record TrainerWorkload(int TrainerId, string Name, int Sessions, decimal HourlyFee);
