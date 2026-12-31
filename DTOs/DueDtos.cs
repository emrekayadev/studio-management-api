using System.ComponentModel.DataAnnotations;

namespace StudioManagement.DTOs;

// Aidat takip listesi ve tahsilat işlemlerinin JSON alanlarını tanımlar.
public record DueListItemDto(
    int MemberId,
    string Member,
    string Period,
    decimal Amount,
    bool IsPaid,
    DateOnly? PaidOn);

public class DueCreateRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir üye seçin.")]
    public int MemberId { get; set; }
    [Required(ErrorMessage = "Dönem zorunludur (yyyy-MM).")]
    public string Period { get; set; } = "";
    [Required(ErrorMessage = "Aidat tutarı zorunludur.")]
    [Range(typeof(decimal), "0", "1000000", ErrorMessage = "Tutar 0 ile 1000000 arasında olmalıdır.")]
    public decimal? Amount { get; set; }
    public bool IsPaid { get; set; }
}

public class DueStatusRequest
{
    [Required(ErrorMessage = "Ödeme durumu (isPaid) zorunludur.")]
    public bool? IsPaid { get; set; }
}
