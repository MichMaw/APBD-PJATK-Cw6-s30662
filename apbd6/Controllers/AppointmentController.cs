using apbd6.Services;
using Microsoft.AspNetCore.Mvc;
using apbd6.Exceptions;
using apbd6.DTOs;
namespace apbd6.Controllers;

[ApiController]
[Route("api/appointments")]
public class AppointmentController(IAppointmentService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(string? status, string? patientLastName)
    {
        return Ok(await service.GetAppointments(status, patientLastName));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        try
        {
            return Ok(await service.GetAppointment(id));
        }
        catch (NotFoundException e)
        {
            return NotFound(e.Message);
        }
    }
    [HttpPost]
    public async Task<IActionResult> Create(CreateAppointmentDto dto)
    {
        try
        {
            await service.CreateAppointment(dto);
            return StatusCode(201);
        }
        catch (NotFoundException e)
        {
            return NotFound(e.Message);
        }
        catch (ConflictException e)
        {
            return Conflict(e.Message);
        }
        catch (BadRequestException e)
        {
            return BadRequest(e.Message);
        }
    }
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            await service.DeleteAppointment(id);
            return NoContent();
        }
        catch (NotFoundException e)
        {
            return NotFound(e.Message);
        }
        catch (ConflictException e)
        {
            return Conflict(e.Message);
        }
    }
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, UpdateAppointmentDto dto)
    {
        try
        {
            await service.UpdateAppointment(id, dto);
            return Ok();
        }
        catch (NotFoundException e)
        {
            return NotFound(new { message = e.Message });
        }
        catch (ConflictException e)
        {
            return Conflict(new { message = e.Message });
        }
        catch (BadRequestException e)
        {
            return BadRequest(new { message = e.Message });
        }
    }
}