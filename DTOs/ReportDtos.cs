namespace StudioManagement.DTOs;

// Collected (tahsilat) ile Pending (bekleyen) bilerek ayrı alanlardır; birbirine eklenmez.
public record RevenueReportDto(
    string Range,
    DateOnly StartDate,
    DateOnly EndDate,
    decimal Collected,
    int CollectedCount,
    decimal Pending,
    int PendingCount,
    decimal TrainerCost,
    IReadOnlyList<DailyCollectionDto> Daily,
    IReadOnlyList<TrainerCostDto> Trainers,
    string Currency);

public record DailyCollectionDto(DateOnly Date, decimal Amount);
public record TrainerCostDto(int TrainerId, string Name, int Sessions, decimal HourlyFee, decimal Total);
