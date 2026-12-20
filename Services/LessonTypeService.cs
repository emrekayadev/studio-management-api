using System.ComponentModel.DataAnnotations;
using StudioManagement.DTOs;
using StudioManagement.Models;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

// Ders türlerini ve aralarındaki ön koşulu yönetir; kullanılan ders türü silinemez.
public class LessonTypeService(IStudioRepository repository)
{
    public IReadOnlyList<LessonTypeDto> GetLessonTypes()
    {
        var lessons = repository.GetLessonTypes();
        var names = lessons.ToDictionary(x => x.Id, x => x.Name);
        return lessons.Select(x => new LessonTypeDto(x.Id, x.Name, x.PrerequisiteId,
            x.PrerequisiteId is { } id ? names[id] : null)).ToArray();
    }

    public LessonTypeDto GetById(int id)
        => GetLessonTypes().FirstOrDefault(x => x.Id == id) ?? throw new KeyNotFoundException("Ders türü bulunamadı.");

    public LessonTypeDto Create(LessonTypeRequest request)
    {
        var all = repository.GetLessonTypes();
        var saved = repository.AddLessonType(UniqueName(all, request.Name, exceptId: null),
            ValidatePrerequisite(all, null, request.PrerequisiteId));
        return GetById(saved.Id);
    }

    public LessonTypeDto Update(int id, LessonTypeRequest request)
    {
        GetById(id);
        var all = repository.GetLessonTypes();
        repository.UpdateLessonType(new LessonType(id, UniqueName(all, request.Name, id),
            ValidatePrerequisite(all, id, request.PrerequisiteId)));
        return GetById(id);
    }

    public void Delete(int id)
    {
        var lesson = GetById(id);
        var sessions = repository.CountSessionsByLessonType(id);
        var members = repository.CountEnrollmentsByLessonType(id);
        if (sessions > 0 || members > 0)
            throw new ConflictException(
                $"{lesson.Name} silinemez: {sessions} oturum ve {members} üye kaydı bu ders türüne bağlı. Önce bu kayıtları değiştirin.");
        var dependents = repository.GetLessonTypes().Where(x => x.PrerequisiteId == id).Select(x => x.Name).ToArray();
        if (dependents.Length > 0)
            throw new ConflictException($"{lesson.Name} silinemez: şu derslerin ön koşulu: {string.Join(", ", dependents)}.");
        repository.DeleteLessonType(id);
    }

    private static string UniqueName(IReadOnlyList<LessonType> all, string? value, int? exceptId)
    {
        var name = InputRules.Name(value, "Ders türü adı");
        if (all.Any(x => x.Id != exceptId && InputRules.SameName(x.Name, name)))
            throw new ConflictException($"“{name}” adında bir ders türü zaten var.");
        return name;
    }

    // A dersi B'yi, B dersi A'yı beklerse kimse ikisine de giremez; zincir izlenip döngü reddedilir.
    private static int? ValidatePrerequisite(IReadOnlyList<LessonType> all, int? id, int? prerequisiteId)
    {
        if (prerequisiteId is null) return null;
        var byId = all.ToDictionary(x => x.Id);
        if (!byId.ContainsKey(prerequisiteId.Value)) throw new ValidationException("Seçilen ön koşul dersi mevcut değil.");
        for (int? current = prerequisiteId; current is not null; current = byId[current.Value].PrerequisiteId)
            if (current == id) throw new ValidationException("Bir ders kendisinin ön koşulu olamaz; seçim döngü oluşturuyor.");
        return prerequisiteId;
    }
}
