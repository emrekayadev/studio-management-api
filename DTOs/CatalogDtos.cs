using System.ComponentModel.DataAnnotations;

namespace StudioManagement.DTOs;

// Seçim listeleriyle eğitmen ücreti için API’nin aldığı ve gönderdiği alanları tanımlar.
public record LookupDto(int Id, string Name);
public record TrainerFeeDto(int TrainerId, decimal HourlyFee, string Currency);

public class TrainerFeeRequest
{
    [Required(ErrorMessage = "Saatlik ücret zorunludur.")]
    [Range(typeof(decimal), "0", "1000000", ErrorMessage = "Ücret 0 ile 1000000 arasında olmalıdır.")]
    public decimal? HourlyFee { get; set; }
}

// Salon ve ders türü ekleme/güncelleme isteğinin gövdesi.
public class NameRequest
{
    [Required(ErrorMessage = "Ad zorunludur; yalnızca boşluk olamaz.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Ad 2-100 karakter olmalıdır.")]
    public string Name { get; set; } = "";
}

public record TrainerDto(int Id, string Name, decimal HourlyFee);

public class TrainerRequest : NameRequest
{
    [Required(ErrorMessage = "Saatlik ücret zorunludur.")]
    [Range(typeof(decimal), "0", "1000000", ErrorMessage = "Ücret 0 ile 1000000 arasında olmalıdır.")]
    public decimal? HourlyFee { get; set; }
}
