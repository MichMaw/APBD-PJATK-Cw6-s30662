using apbd6.DTOs;

namespace apbd6.Services;

public interface IAppointmentService
{
    Task<List<AppointmentListDto>> GetAppointments(string? status, string? patientLastName);

    Task<object> GetAppointment(int id);

    Task CreateAppointment(CreateAppointmentDto dto);

    Task DeleteAppointment(int id);

    Task UpdateAppointment(int id, UpdateAppointmentDto dto);
}