namespace StudioManagement.DTOs;

// Giriş yapmamış ziyaretçiye gösterilenler. Üye, eğitmen ve para bilgisi bilerek yoktur.
public record PublicLessonDto(string Name, string? Prerequisite);
public record PublicSessionDto(DateOnly Date, string Time, string Lesson, string Room, bool HasSpace);
public record PublicProgramDto(IReadOnlyList<PublicLessonDto> Lessons, IReadOnlyList<PublicSessionDto> Sessions);
