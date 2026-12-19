namespace StudioManagement.Models;

// Panele giriş yapabilen çalışan. Şifrenin kendisi değil, geri çevrilemeyen özeti (PasswordHash) saklanır.
public record Staff(
    int Id,
    string Name,
    string Username,
    string PasswordHash,
    string Role,
    bool IsActive = true,
    int FailedCount = 0,
    DateTime? LockedUntil = null);

public static class StaffRoles
{
    public const string Manager = "yonetici"; // her şeye erişir
    public const string Employee = "personel"; // günlük işler: üye, ders programı, kayıt, aidat
    public static readonly string[] All = [Manager, Employee];
}
