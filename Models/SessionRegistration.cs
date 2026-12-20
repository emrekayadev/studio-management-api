namespace StudioManagement.Models;

// Bir üyenin belirli bir oturuma kaydı. Id kayıt sırasını verir; bekleme listesi bu sıradan hesaplanır.
// Enrollment'tan farkı: Enrollment üyenin ders TÜRÜ seçimidir, bu kayıt tek bir oturuma katılımdır.
public record SessionRegistration(
    int Id,
    int SessionId,
    int MemberId);
