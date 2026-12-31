namespace StudioManagement.Models;

// Programdaki tek ders. Capacity, kesin kayıt alınabilecek kişi sayısıdır.
public record Session(
    int Id,
    DateOnly Date,
    TimeOnly Time,
    int LessonTypeId,
    int RoomId,
    int TrainerId,
    int Capacity = 10);
