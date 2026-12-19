using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

// Ders türlerinin CRUD isteklerini LessonTypeService'e iletir.
[ApiController]
[Route("api/lesson-types")]
public class LessonTypesController(LessonTypeService service) : ControllerBase
{
    [HttpGet("getLessonTypes")]
    public ActionResult<IReadOnlyList<LookupDto>> GetLessonTypes()
    {
        return Ok(service.GetLessonTypes());
    }

    [HttpGet("getLessonTypeById/{id:int}")]
    public ActionResult<LookupDto> GetById(int id)
    {
        return Ok(service.GetById(id));
    }

    [HttpPost("createLessonType")]
    public ActionResult<LookupDto> Create(NameRequest request)
    {
        var lesson = service.Create(request);
        return CreatedAtAction(nameof(GetById), new { id = lesson.Id }, lesson);
    }

    [HttpPut("updateLessonType/{id:int}")]
    public ActionResult<LookupDto> Update(int id, NameRequest request)
    {
        return Ok(service.Update(id, request));
    }

    // Başarılı silme 204 döner; bağlı kayıt varsa servis 409 Conflict üretir.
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
