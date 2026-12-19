namespace StudioManagement.Models;

// PrerequisiteId: bu dersten önce alınması gereken ders türü. Boşsa derse herkes katılabilir.
public record LessonType(
    int Id,
    string Name,
    int? PrerequisiteId = null);
