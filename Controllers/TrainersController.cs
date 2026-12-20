using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Models;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

// Eğitmenlerin CRUD ve saatlik ücret isteklerini TrainerService'e iletir.
[ApiController]
[Route("api/trainers")]
public class TrainersController(TrainerService service) : ControllerBase
{
    [HttpGet("getTrainers")]
    public ActionResult<IReadOnlyList<TrainerDto>> GetTrainers()
    {
        return Ok(service.GetTrainers(includeFees: User.IsInRole(StaffRoles.Manager)));
    }

    [Authorize(Roles = StaffRoles.Manager)]
    [HttpGet("getTrainerById/{id:int}")]
    public ActionResult<TrainerDto> GetById(int id)
    {
        return Ok(service.GetById(id));
    }

    [Authorize(Roles = StaffRoles.Manager)]
    [HttpPost("createTrainer")]
    public ActionResult<TrainerDto> Create(TrainerRequest request)
    {
        var trainer = service.Create(request);
        return CreatedAtAction(nameof(GetById), new { id = trainer.Id }, trainer);
    }

    [Authorize(Roles = StaffRoles.Manager)]
    [HttpPut("updateTrainer/{id:int}")]
    public ActionResult<TrainerDto> Update(int id, TrainerRequest request)
    {
        return Ok(service.Update(id, request));
    }

    // Başarılı silme 204 döner; bağlı kayıt varsa servis 409 Conflict üretir.
    [Authorize(Roles = StaffRoles.Manager)]
    [HttpDelete("deleteTrainer/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public IActionResult Delete(int id)
    {
        service.Delete(id);
        return NoContent();
    }

    [Authorize(Roles = StaffRoles.Manager)]
    [HttpGet("getTrainerFee/{id:int}")]
    public ActionResult<TrainerFeeDto> GetFee(int id)
    {
        return Ok(service.GetTrainerFee(id));
    }

    [Authorize(Roles = StaffRoles.Manager)]
    [HttpPut("updateTrainerFee/{id:int}")]
    public ActionResult<TrainerFeeDto> UpdateFee(int id, TrainerFeeRequest request)
    {
        return Ok(service.UpdateTrainerFee(id, request));
    }
}
