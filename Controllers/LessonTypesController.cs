using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Models;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

// Ders türlerinin CRUD isteklerini LessonTypeService'e iletir.
[ApiController]
[Route("api/lesson-types")]
public class LessonTypesController(LessonTypeService service) : ControllerBase
{
    [HttpGet("getLessonTypes")]
    public ActionResult<IReadOnlyList<LessonTypeDto>> GetLessonTypes()
    {
        return Ok(service.GetLessonTypes());
    }

    [HttpGet("getLessonTypeById/{id:int}")]
    public ActionResult<LessonTypeDto> GetById(int id)
    {
        return Ok(service.GetById(id));
    }

    [Authorize(Roles = StaffRoles.Manager)]
    [HttpPost("createLessonType")]
    public ActionResult<LessonTypeDto> Create(LessonTypeRequest request)
    {
        var lesson = service.Create(request);
        return CreatedAtAction(nameof(GetById), new { id = lesson.Id }, lesson);
    }

    [Authorize(Roles = StaffRoles.Manager)]
    [HttpPut("updateLessonType/{id:int}")]
    public ActionResult<LessonTypeDto> Update(int id, LessonTypeRequest request)
    {
        return Ok(service.Update(id, request));
    }

    // Başarılı silme 204 döner; bağlı kayıt varsa servis 409 Conflict üretir.
    [Authorize(Roles = StaffRoles.Manager)]
    [HttpDelete("deleteLessonType/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public IActionResult Delete(int id)
    {
        service.Delete(id);
        return NoContent();
    }
}
