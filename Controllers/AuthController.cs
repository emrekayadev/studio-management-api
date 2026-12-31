using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

// Giriş, çıkış, ilk kurulum ve kendi şifresini değiştirme istekleri.
[ApiController]
[Route("api/auth")]
public class AuthController(AuthService service) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet("getSetupStatus")]
    public ActionResult<SetupStatusDto> GetSetupStatus() => Ok(service.GetSetupStatus());

    [AllowAnonymous]
    [HttpPost("setup")]
    public ActionResult<LoginResultDto> Setup(SetupRequest request) => Ok(service.Setup(request));

    [AllowAnonymous]
    [HttpPost("login")]
    public ActionResult<LoginResultDto> Login(LoginRequest request) => Ok(service.Login(request));

    [HttpPost("logout")]
    public IActionResult Logout()
    {
        service.Logout(TokenAuthenticationHandler.ReadToken(Request)!);
        return NoContent();
    }

    [HttpPut("changePassword")]
    public ActionResult<LoginResultDto> ChangePassword(PasswordChangeRequest request)
        => Ok(service.ChangePassword(int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!), request));
}
