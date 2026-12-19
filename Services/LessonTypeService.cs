using StudioManagement.DTOs;
using StudioManagement.Models;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

// Ders türlerini yönetir; oturumu veya kayıtlı üyesi olan ders türü silinemez.
public class LessonTypeService(IStudioRepository repository)
{
    public IReadOnlyList<LookupDto> GetLessonTypes() => repository.GetLessonTypes().Select(ToDto).ToArray();
    public LookupDto GetById(int id) => ToDto(GetRequiredLessonType(id));

    public LookupDto Create(NameRequest request)
        => ToDto(repository.AddLessonType(ValidateUniqueName(request.Name, exceptId: null)));

    public LookupDto Update(int id, NameRequest request)
    {
        GetRequiredLessonType(id);
        repository.UpdateLessonType(new LessonType(id, ValidateUniqueName(request.Name, id)));
        return GetById(id);
    }

    public void Delete(int id)
    {
        var lesson = GetRequiredLessonType(id);
        var sessions = repository.CountSessionsByLessonType(id);
        var members = repository.CountEnrollmentsByLessonType(id);
        if (sessions > 0 || members > 0)
            throw new ConflictException(
                $"{lesson.Name} silinemez: {sessions} oturum ve {members} üye kaydı bu ders türüne bağlı. Önce bu kayıtları değiştirin.");
        repository.DeleteLessonType(id);
    }

    private LessonType GetRequiredLessonType(int id)
        => repository.GetLessonType(id) ?? throw new KeyNotFoundException("Ders türü bulunamadı.");
    private static LookupDto ToDto(LessonType lesson) => new(lesson.Id, lesson.Name);

    private string ValidateUniqueName(string? value, int? exceptId)
    {
        var name = InputRules.Name(value, "Ders türü adı");
        if (repository.GetLessonTypes().Any(x => x.Id != exceptId && InputRules.SameName(x.Name, name)))
            throw new ConflictException($"“{name}” adında bir ders türü zaten var.");
        return name;
    }
}
