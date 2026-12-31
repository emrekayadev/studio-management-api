using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Npgsql;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

// Geçersiz giriş (400), başarısız oturum açma (401), bulunamayan kayıt (404), kayıt çakışması (409) ve
// veritabanı hatasını (503) farklı HTTP durumlarıyla döndürür.
public class ApiExceptionFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        var status = context.Exception switch
        {
            ValidationException => StatusCodes.Status400BadRequest,
            LoginFailedException => StatusCodes.Status401Unauthorized,
            KeyNotFoundException => StatusCodes.Status404NotFound,
            ConflictException => StatusCodes.Status409Conflict,
            // Servis kontrolünden sonra başka bir istek kaydı bağlarsa son sözü veritabanı söyler.
            PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation or PostgresErrorCodes.UniqueViolation }
                => StatusCodes.Status409Conflict,
            NpgsqlException => StatusCodes.Status503ServiceUnavailable,
            _ => 0
        };
        // Tanınmayan hataları burada değiştirmeyiz; ASP.NET Core kendi hata akışını işletir.
        if (status == 0) return;
        context.Result = new ObjectResult(new ProblemDetails
        {
            Status = status,
            Title = status switch { 400 => "Giriş geçersiz.", 401 => "Giriş yapılamadı.", 404 => "Kayıt bulunamadı.", 409 => "İşlem mevcut kayıtlarla çakışıyor.", _ => "Veritabanı işlemi tamamlanamadı." },
            Detail = context.Exception switch
            {
                // Veritabanının ham hata metni istemciye gönderilmez.
                PostgresException when status == 409 => "Kayıt başka kayıtlara bağlı veya aynı kayıt zaten var. Listeyi yenileyip tekrar deneyin.",
                NpgsqlException => "Backend veritabanı bağlantısını ve şemasını kontrol edin.",
                _ => context.Exception.Message
            }
        }) { StatusCode = status };
        context.ExceptionHandled = true;
    }
}
