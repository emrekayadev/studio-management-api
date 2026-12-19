namespace StudioManagement.Services;

// İstek biçim olarak doğrudur ama mevcut kayıtlarla çakışır (örneğin sınıfa bağlı oturum vardır).
// ApiExceptionFilter bu hatayı HTTP 409 Conflict yanıtına çevirir.
public class ConflictException(string message) : Exception(message);
