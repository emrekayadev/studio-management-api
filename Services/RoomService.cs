using StudioManagement.DTOs;
using StudioManagement.Models;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

// Salonları yönetir; programda kullanılan bir salonun yanlışlıkla silinmesini engeller.
public class RoomService(IStudioRepository repository)
{
    public IReadOnlyList<LookupDto> GetRooms() => repository.GetRooms().Select(ToDto).ToArray();
    public LookupDto GetById(int id) => ToDto(GetRequiredRoom(id));

    public LookupDto Create(NameRequest request)
        => ToDto(repository.AddRoom(ValidateUniqueName(request.Name, exceptId: null)));

    public LookupDto Update(int id, NameRequest request)
    {
        GetRequiredRoom(id);
        repository.UpdateRoom(new Room(id, ValidateUniqueName(request.Name, id)));
        return GetById(id);
    }

    public void Delete(int id)
    {
        var room = GetRequiredRoom(id);
        var sessions = repository.CountSessionsByRoom(id);
        // İş kuralı burada: bağlı oturum varken salon silinmez, kullanıcıya ne yapacağı söylenir.
        if (sessions > 0)
            throw new ConflictException(
                $"{room.Name} silinemez: bu salona bağlı {sessions} oturum var. Önce oturumları başka salona taşıyın veya silin.");
        repository.DeleteRoom(id);
    }

    private Room GetRequiredRoom(int id) => repository.GetRoom(id) ?? throw new KeyNotFoundException("Salon bulunamadı.");
    private static LookupDto ToDto(Room room) => new(room.Id, room.Name);

    private string ValidateUniqueName(string? value, int? exceptId)
    {
        var name = InputRules.Name(value, "Salon adı");
        if (repository.GetRooms().Any(x => x.Id != exceptId && InputRules.SameName(x.Name, name)))
            throw new ConflictException($"“{name}” adında bir salon zaten var.");
        return name;
    }
}
