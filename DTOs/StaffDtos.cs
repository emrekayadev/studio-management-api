using System.ComponentModel.DataAnnotations;

namespace StudioManagement.DTOs;

// Giriş ve personel yönetimi JSON alanları. Şifre özeti hiçbir yanıtta yer almaz.
public record StaffDto(int Id, string Name, string Username, string Role, bool IsActive);
public record LoginResultDto(string Token, DateTime ExpiresAt, StaffDto Staff);
public record SetupStatusDto(bool NeedsSetup, bool NeedsCode);

public class LoginRequest
{
    [Required(ErrorMessage = "Kullanıcı adı zorunludur."), StringLength(30, ErrorMessage = "Kullanıcı adı en fazla 30 karakterdir.")]
    public string Username { get; set; } = "";
    [Required(ErrorMessage = "Şifre zorunludur."), StringLength(100, ErrorMessage = "Şifre en fazla 100 karakterdir.")]
    public string Password { get; set; } = "";
}

public class StaffUpdateRequest
{
    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    public string Name { get; set; } = "";
    [Required(ErrorMessage = "Kullanıcı adı zorunludur.")]
    [RegularExpression(@"^[a-zA-Z0-9._-]{3,30}$", ErrorMessage = "Kullanıcı adı 3-30 karakter olmalı; Türkçe harf ve boşluk içeremez.")]
    public string Username { get; set; } = "";
    [Required(ErrorMessage = "Yetki seçin.")]
    public string Role { get; set; } = "";
    public bool IsActive { get; set; } = true;
}

public class StaffCreateRequest : StaffUpdateRequest
{
    [Required(ErrorMessage = "Şifre zorunludur."), StringLength(100, MinimumLength = 8, ErrorMessage = "Şifre 8-100 karakter olmalıdır.")]
    public string Password { get; set; } = "";
}

public class SetupRequest
{
    public string? Code { get; set; }
    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    public string Name { get; set; } = "";
    [Required(ErrorMessage = "Kullanıcı adı zorunludur.")]
    [RegularExpression(@"^[a-zA-Z0-9._-]{3,30}$", ErrorMessage = "Kullanıcı adı 3-30 karakter olmalı; Türkçe harf ve boşluk içeremez.")]
    public string Username { get; set; } = "";
    [Required(ErrorMessage = "Şifre zorunludur."), StringLength(100, MinimumLength = 8, ErrorMessage = "Şifre 8-100 karakter olmalıdır.")]
    public string Password { get; set; } = "";
}

public class PasswordResetRequest
{
    [Required(ErrorMessage = "Yeni şifre zorunludur."), StringLength(100, MinimumLength = 8, ErrorMessage = "Şifre 8-100 karakter olmalıdır.")]
    public string NewPassword { get; set; } = "";
}

public class PasswordChangeRequest : PasswordResetRequest
{
    [Required(ErrorMessage = "Mevcut şifre zorunludur.")]
    public string CurrentPassword { get; set; } = "";
}
