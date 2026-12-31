namespace StudioManagement.Services;

// Yanlış kullanıcı adı/şifre veya kurulum kodu. ApiExceptionFilter bunu HTTP 401 yanıtına çevirir.
public class LoginFailedException(string message) : Exception(message);
