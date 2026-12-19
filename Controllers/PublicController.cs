using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

// Giriş yapmadan açılan tanıtım sayfasının tek veri ucu.
[ApiController]
[AllowAnonymous]
[Route("api/public")]
public class PublicController(PublicProgramService service) : ControllerBase
{
    [HttpGet("getProgram")]
    public ActionResult<PublicProgramDto> GetProgram() => Ok(service.GetProgram());
}
