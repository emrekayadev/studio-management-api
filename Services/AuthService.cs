using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using StudioManagement.DTOs;
using StudioManagement.Models;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

// Giriş, çıkış, ilk yönetici kurulumu ve kişinin kendi şifresini değiştirmesi.
public class AuthService(IStaffRepository repository, IConfiguration configuration)
{
    private const int MaxFailures = 5;
    private static readonly TimeSpan LockTime = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan TokenLife = TimeSpan.FromHours(12);
    private static readonly PasswordHasher<string> Hasher = new();
    // Kullanıcı yokken de aynı süre harcanır; yanıt süresinden hangi adların kayıtlı olduğu anlaşılmaz.
    private static readonly string DummyHash = HashPassword(Guid.NewGuid().ToString());

    public static string HashPassword(string password) => Hasher.HashPassword("", password);
    private static bool PasswordMatches(string hash, string password)
        => Hasher.VerifyHashedPassword("", hash, password) != PasswordVerificationResult.Failed;
    private static string HashToken(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    public LoginResultDto Login(LoginRequest request)
    {
        var staff = repository.FindByUsername(NormalizeUsername(request.Username));
        if (staff?.LockedUntil > DateTime.UtcNow)
            throw new LoginFailedException("Çok fazla yanlış deneme yapıldı. Birkaç dakika sonra tekrar deneyin.");
        var matches = PasswordMatches(staff?.PasswordHash ?? DummyHash, request.Password);
        if (staff is null || !matches || !staff.IsActive)
        {
            if (staff is not null && !matches) repository.RecordFailure(staff.Id, MaxFailures, DateTime.UtcNow + LockTime);
            // Hangisinin yanlış olduğu söylenmez; kötü niyetli birine ipucu verilmez.
            throw new LoginFailedException("Kullanıcı adı veya şifre yanlış.");
        }
        if (staff.FailedCount > 0 || staff.LockedUntil is not null) repository.ClearFailures(staff.Id);
        return CreateLogin(staff);
    }

    public Staff? FindByToken(string token) => repository.FindByToken(HashToken(token), DateTime.UtcNow);
    public void Logout(string token) => repository.DeleteToken(HashToken(token));

    public SetupStatusDto GetSetupStatus() => new(repository.GetStaff().Count == 0, SetupCode is not null);

    // Hiç hesap yokken ilk yöneticiyi oluşturur. Canlıda kurulum kodu istenir; siteyi ilk bulan yönetici olamaz.
    public LoginResultDto Setup(SetupRequest request)
    {
        if (repository.GetStaff().Count > 0) throw new ConflictException("Kurulum tamamlanmış. Hesabınızla giriş yapın.");
        if (SetupCode is { } code && !CryptographicOperations.FixedTimeEquals(
                SHA256.HashData(Encoding.UTF8.GetBytes(code)), SHA256.HashData(Encoding.UTF8.GetBytes(request.Code?.Trim() ?? ""))))
            throw new LoginFailedException("Kurulum kodu yanlış.");
        var manager = new Staff(0, InputRules.Name(request.Name, "Ad soyad"), NormalizeUsername(request.Username),
            HashPassword(request.Password), StaffRoles.Manager);
        return CreateLogin(repository.AddStaff(manager, onlyIfEmpty: true)
            ?? throw new ConflictException("Kurulum tamamlanmış. Hesabınızla giriş yapın."));
    }

    public LoginResultDto ChangePassword(int staffId, PasswordChangeRequest request)
    {
        var staff = repository.GetStaffById(staffId) ?? throw new KeyNotFoundException("Hesap bulunamadı.");
        if (!PasswordMatches(staff.PasswordHash, request.CurrentPassword)) throw new ValidationException("Mevcut şifre yanlış.");
        repository.UpdatePassword(staffId, HashPassword(request.NewPassword));
        // Eski şifreyle açılmış bütün girişler kapanır; bu kişiye yeni giriş verilir.
        repository.DeleteTokensOf(staffId);
        return CreateLogin(staff);
    }

    public static string NormalizeUsername(string username) => username.Trim().ToLowerInvariant();
    public static StaffDto ToDto(Staff staff) => new(staff.Id, staff.Name, staff.Username, staff.Role, staff.IsActive);

    private string? SetupCode => configuration["Setup:Code"]?.Trim() is { Length: > 0 } code ? code : null;

    private LoginResultDto CreateLogin(Staff staff)
    {
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var expires = DateTime.UtcNow + TokenLife;
        repository.AddToken(HashToken(token), staff.Id, expires);
        return new LoginResultDto(token, expires, ToDto(staff));
    }
}
