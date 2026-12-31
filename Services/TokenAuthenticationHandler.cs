using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace StudioManagement.Services;

// Her istekte "Authorization: Bearer <token>" başlığını okur, çalışanı bulur ve yetkisini isteğe ekler.
public class TokenAuthenticationHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger,
    UrlEncoder encoder, AuthService auth) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "Token";

    public static string? ReadToken(HttpRequest request)
    {
        var header = request.Headers.Authorization.ToString();
        return header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? header[7..].Trim() : null;
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (ReadToken(Request) is not { Length: > 0 } token) return Task.FromResult(AuthenticateResult.NoResult());
        if (auth.FindByToken(token) is not { } staff) return Task.FromResult(AuthenticateResult.Fail("Geçersiz giriş."));
        var identity = new ClaimsIdentity([
            new Claim(ClaimTypes.NameIdentifier, staff.Id.ToString()),
            new Claim(ClaimTypes.Name, staff.Name),
            new Claim(ClaimTypes.Role, staff.Role)
        ], SchemeName);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName)));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties) => Results.Problem(statusCode: 401,
        title: "Giriş gerekli.", detail: "Giriş yapmadınız veya girişinizin süresi doldu.").ExecuteAsync(Context);
    protected override Task HandleForbiddenAsync(AuthenticationProperties properties) => Results.Problem(statusCode: 403,
        title: "Yetkiniz yok.", detail: "Bu işlemi yalnızca yönetici yapabilir.").ExecuteAsync(Context);
}
