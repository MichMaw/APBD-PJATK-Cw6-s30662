using System.ComponentModel.DataAnnotations;
namespace apbd6.DTOs;

public class CreateAppointmentDto
{
    [Required]
    public int IdPatient { get; set; }

    [Required]
    public int IdDoctor { get; set; }

    [Required]
    public DateTime AppointmentDate { get; set; }

    [Required, MaxLength(250)]
    public string Reason { get; set; } = string.Empty;
}