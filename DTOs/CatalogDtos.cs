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

// Sınıf ekleme/güncelleme isteğinin gövdesi; ders türü ve eğitmen istekleri buna alan ekler.
public class NameRequest
{
    [Required(ErrorMessage = "Ad zorunludur; yalnızca boşluk olamaz.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Ad 2-100 karakter olmalıdır.")]
    public string Name { get; set; } = "";
}

public record LessonTypeDto(int Id, string Name, int? PrerequisiteId, string? Prerequisite);

public class LessonTypeRequest : NameRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir ön koşul dersi seçin.")]
    public int? PrerequisiteId { get; set; }
}

// HourlyFee yalnızca yöneticiye dolu gelir.
public record TrainerDto(int Id, string Name, decimal? HourlyFee);

public class TrainerRequest : NameRequest
{
    [Required(ErrorMessage = "Saatlik ücret zorunludur.")]
    [Range(typeof(decimal), "0", "1000000", ErrorMessage = "Ücret 0 ile 1000000 arasında olmalıdır.")]
    public decimal? HourlyFee { get; set; }
}
