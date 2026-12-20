using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Models;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

// Sınıfların listeleme, ekleme, güncelleme ve silme isteklerini RoomService'e iletir.
[ApiController]
[Route("api/rooms")]
public class RoomsController(RoomService service) : ControllerBase
{
    [HttpGet("getRooms")]
    public ActionResult<IReadOnlyList<LookupDto>> GetRooms()
    {
        return Ok(service.GetRooms());
    }

    [HttpGet("getRoomById/{id:int}")]
    public ActionResult<LookupDto> GetById(int id)
    {
        return Ok(service.GetById(id));
    }

    [Authorize(Roles = StaffRoles.Manager)]
    [HttpPost("createRoom")]
    public ActionResult<LookupDto> Create(NameRequest request)
    {
        var room = service.Create(request);
        return CreatedAtAction(nameof(GetById), new { id = room.Id }, room);
    }

    [Authorize(Roles = StaffRoles.Manager)]
    [HttpPut("updateRoom/{id:int}")]
    public ActionResult<LookupDto> Update(int id, NameRequest request)
    {
        return Ok(service.Update(id, request));
    }

    // Başarılı silme 204 döner; bağlı kayıt varsa servis 409 Conflict üretir.
    [Authorize(Roles = StaffRoles.Manager)]
    [HttpDelete("deleteRoom/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public IActionResult Delete(int id)
    {
        service.Delete(id);
        return NoContent();
    }
}
