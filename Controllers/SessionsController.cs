using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

// Program (oturum) ve oturum katılımcısı isteklerini ilgili servislere iletir.
[ApiController]
[Route("api/sessions")]
public class SessionsController(SessionService service, SessionRegistrationService registrations) : ControllerBase
{
    [HttpGet("getTodaySessions")]
    public ActionResult<IReadOnlyList<TodaySessionDto>> GetToday()
    {
        return Ok(service.GetToday());
    }

    [HttpGet("getSessions")]
    public ActionResult<IReadOnlyList<SessionDto>> GetSessions([FromQuery] DateOnly? date, [FromQuery] int? roomId,
        [FromQuery] DateOnly? startDate, [FromQuery] DateOnly? endDate)
        => Ok(service.GetSessions(date, roomId, startDate, endDate));

    [HttpGet("getSessionById/{id:int}")]
    public ActionResult<SessionDto> GetById(int id)
    {
        return Ok(service.GetById(id));
    }

    [HttpPost("createSession")]
    public ActionResult<SessionDto> Create(SessionRequest request)
    {
        var session = service.Create(request);
        // 201 yanıtının Location başlığı, yeni oturumun okunabileceği adresi gösterir.
        return CreatedAtAction(nameof(GetById), new { id = session.Id }, session);
    }

    [HttpPut("updateSession/{id:int}")]
    public ActionResult<SessionDto> Update(int id, SessionRequest request)
    {
        return Ok(service.Update(id, request));
    }

    [HttpDelete("deleteSession/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public IActionResult Delete(int id)
    {
        service.Delete(id);
        return NoContent();
    }

    [HttpGet("getSessionMembers/{id:int}")]
    public ActionResult<SessionMembersDto> GetMembers(int id)
    {
        return Ok(registrations.GetMembers(id));
    }

    [HttpPost("addSessionMember/{id:int}")]
    [ProducesResponseType<SessionMembersDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public ActionResult<SessionMembersDto> AddMember(int id, SessionMemberRequest request)
    {
        return Ok(registrations.Add(id, request));
    }

    // Yanlış kaydı kaldırır ve güncel katılımcı listesini döndürür.
    [HttpDelete("removeSessionMember/{id:int}/{memberId:int}")]
    [ProducesResponseType<SessionMembersDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public ActionResult<SessionMembersDto> RemoveMember(int id, int memberId)
    {
        return Ok(registrations.Remove(id, memberId));
    }
}
