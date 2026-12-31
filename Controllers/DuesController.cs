using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Models;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

// Aidat takip listesini ve tahsilat işlemlerini MembershipFeeService'e iletir.
[ApiController]
[Route("api/dues")]
public class DuesController(MembershipFeeService service) : ControllerBase
{
    [HttpGet("getDues")]
    public ActionResult<IReadOnlyList<DueListItemDto>> GetDues([FromQuery] string? period, [FromQuery] bool? isPaid)
    {
        return Ok(service.GetDues(period, isPaid));
    }

    [HttpPost("createDue")]
    [ProducesResponseType<DueListItemDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public ActionResult<DueListItemDto> Create(DueCreateRequest request)
    {
        var due = service.CreateDue(request);
        return CreatedAtAction(nameof(GetDues), new { period = due.Period }, due);
    }

    [HttpPut("updateDueStatus/{memberId:int}/{period}")]
    public ActionResult<DueListItemDto> UpdateStatus(int memberId, string period, DueStatusRequest request)
    {
        return Ok(service.UpdateDueStatus(memberId, period, request));
    }

    // Para kaydını yalnızca yönetici silebilir.
    [Authorize(Roles = StaffRoles.Manager)]
    [HttpDelete("deleteDue/{memberId:int}/{period}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public IActionResult Delete(int memberId, string period)
    {
        service.DeleteDue(memberId, period);
        return NoContent();
    }
}
