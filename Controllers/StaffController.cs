using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Models;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

// Çalışan hesapları. Sınıfın üstündeki Authorize satırı bütün uçları yöneticiye ayırır.
[ApiController]
[Route("api/staff")]
[Authorize(Roles = StaffRoles.Manager)]
public class StaffController(StaffService service) : ControllerBase
{
    [HttpGet("getStaff")]
    public ActionResult<IReadOnlyList<StaffDto>> GetStaff() => Ok(service.GetStaff());

    [HttpPost("createStaff")]
    [ProducesResponseType<StaffDto>(StatusCodes.Status201Created)]
    public ActionResult<StaffDto> Create(StaffCreateRequest request)
        => CreatedAtAction(nameof(GetStaff), service.Create(request));

    [HttpPut("updateStaff/{id:int}")]
    public ActionResult<StaffDto> Update(int id, StaffUpdateRequest request) => Ok(service.Update(id, request));

    [HttpPut("resetStaffPassword/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public IActionResult ResetPassword(int id, PasswordResetRequest request)
    {
        service.ResetPassword(id, request);
        return NoContent();
    }

    [HttpDelete("deleteStaff/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public IActionResult Delete(int id)
    {
        service.Delete(id, int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!));
        return NoContent();
    }
}
