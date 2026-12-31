using System.ComponentModel.DataAnnotations;
using StudioManagement.DTOs;
using StudioManagement.Models;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

// Yöneticinin çalışan hesaplarını yönetmesi. Akademi hiçbir zaman yöneticisiz kalamaz.
public class StaffService(IStaffRepository repository)
{
    public IReadOnlyList<StaffDto> GetStaff() => repository.GetStaff().Select(AuthService.ToDto).ToArray();

    public StaffDto Create(StaffCreateRequest request)
    {
        var staff = Validate(0, request) with { PasswordHash = AuthService.HashPassword(request.Password) };
        return AuthService.ToDto(repository.AddStaff(staff)!);
    }

    public StaffDto Update(int id, StaffUpdateRequest request)
    {
        var current = GetRequired(id);
        var updated = Validate(id, request);
        if (updated.Role != StaffRoles.Manager || !updated.IsActive) EnsureAnotherManager(current);
        repository.UpdateStaff(updated);
        if (!updated.IsActive) repository.DeleteTokensOf(id); // işten ayrılanın açık girişi hemen kapanır
        return AuthService.ToDto(GetRequired(id));
    }

    public void ResetPassword(int id, PasswordResetRequest request)
    {
        GetRequired(id);
        repository.UpdatePassword(id, AuthService.HashPassword(request.NewPassword));
        repository.DeleteTokensOf(id);
    }

    public void Delete(int id, int currentStaffId)
    {
        var staff = GetRequired(id);
        if (id == currentStaffId) throw new ConflictException("Kendi hesabınızı silemezsiniz.");
        EnsureAnotherManager(staff);
        repository.DeleteStaff(id);
    }

    private Staff GetRequired(int id) => repository.GetStaffById(id) ?? throw new KeyNotFoundException("Çalışan bulunamadı.");

    private void EnsureAnotherManager(Staff staff)
    {
        if (staff is not { Role: StaffRoles.Manager, IsActive: true }) return;
        if (!repository.GetStaff().Any(x => x.Id != staff.Id && x is { Role: StaffRoles.Manager, IsActive: true }))
            throw new ConflictException($"{staff.Name} tek yönetici. Önce başka bir çalışanı yönetici yapın.");
    }

    private Staff Validate(int id, StaffUpdateRequest request)
    {
        if (!StaffRoles.All.Contains(request.Role)) throw new ValidationException("Yetki yonetici veya personel olmalıdır.");
        var username = AuthService.NormalizeUsername(request.Username);
        if (repository.FindByUsername(username) is { } same && same.Id != id)
            throw new ConflictException($"“{username}” kullanıcı adı zaten kullanılıyor.");
        return new Staff(id, InputRules.Name(request.Name, "Ad soyad"), username, "", request.Role, request.IsActive);
    }
}
