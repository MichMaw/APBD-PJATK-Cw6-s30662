using Microsoft.Data.SqlClient;
using apbd6.DTOs;
using apbd6.Exceptions;

namespace apbd6.Services;

public class AppointmentService(IConfiguration configuration) : IAppointmentService
{



//----------------------------------------------
    public async Task<List<AppointmentListDto>> GetAppointments(string? status, string? patientLastName)
    {
        List<AppointmentListDto> result = [];

        await using var connection = new SqlConnection(configuration.GetConnectionString("DefaultConnection"));
        await using var command = new SqlCommand();

        command.Connection = connection;
        await connection.OpenAsync();

        command.CommandText = """
                                  select a.IdAppointment,
                                         a.AppointmentDate,
                                         a.Status,
                                         a.Reason,
                                         p.FirstName + ' ' + p.LastName,
                                         p.Email
                                  from Appointments a
                                  join Patients p on p.IdPatient = a.IdPatient
                                  where (@status is null or a.Status = @status)
                                    and (@lastName is null or p.LastName = @lastName)
                                  order by a.AppointmentDate;
                              """;

        command.Parameters.AddWithValue("@status", (object?)status ?? DBNull.Value);
        command.Parameters.AddWithValue("@lastName", (object?)patientLastName ?? DBNull.Value);

        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            result.Add(new AppointmentListDto
            {
                IdAppointment = reader.GetInt32(0),
                AppointmentDate = reader.GetDateTime(1),
                Status = reader.GetString(2),
                Reason = reader.GetString(3),
                PatientFullName = reader.GetString(4),
                PatientEmail = reader.GetString(5)
            });
        }

        return result;
    }


//----------------------------------------------
    public async Task<object> GetAppointment(int id)
    {
        await using var connection = new SqlConnection(configuration.GetConnectionString("DefaultConnection"));
        await using var command = new SqlCommand();

        command.Connection = connection;
        await connection.OpenAsync();

        command.CommandText = """
                                  select a.IdAppointment,
                                         a.AppointmentDate,
                                         a.Status,
                                         a.Reason,
                                         a.InternalNotes,
                                         a.CreatedAt,
                                         p.FirstName + ' ' + p.LastName,
                                         p.Email,
                                         p.PhoneNumber,
                                         d.FirstName + ' ' + d.LastName,
                                         d.LicenseNumber
                                  from Appointments a
                                  join Patients p on p.IdPatient = a.IdPatient
                                  join Doctors d on d.IdDoctor = a.IdDoctor
                                  where a.IdAppointment = @id
                              """;

        command.Parameters.AddWithValue("@id", id);

        await using var reader = await command.ExecuteReaderAsync();

        if (!await reader.ReadAsync())
            throw new NotFoundException($"Appointment {id} not found");

        return new
        {
            IdAppointment = reader.GetInt32(0),
            AppointmentDate = reader.GetDateTime(1),
            Status = reader.GetString(2),
            Reason = reader.GetString(3),
            InternalNotes = reader.IsDBNull(4) ? null : reader.GetString(4),
            CreatedAt = reader.GetDateTime(5),
            PatientFullName = reader.GetString(6),
            PatientEmail = reader.GetString(7),
            PatientPhone = reader.GetString(8),
            DoctorFullName = reader.GetString(9),
            LicenseNumber = reader.GetString(10)
        };
    }




//----------------------------------------------
  public async Task CreateAppointment(CreateAppointmentDto dto)
{
    await using var connection =
        new SqlConnection(configuration.GetConnectionString("DefaultConnection"));

    await connection.OpenAsync();

    await using var command = new SqlCommand();
    command.Connection = connection;


    command.CommandText = """SELECT 1 FROM Patients WHERE IdPatient = @id AND IsActive = 1""";
    command.Parameters.AddWithValue("@id", dto.IdPatient);

    var patient = await command.ExecuteScalarAsync();
    if (patient is null)
        throw new NotFoundException("Patient not found");

    command.Parameters.Clear();

    command.CommandText = """SELECT 1 FROM Doctors WHERE IdDoctor = @id AND IsActive = 1""";
    command.Parameters.AddWithValue("@id", dto.IdDoctor);

    var doctor = await command.ExecuteScalarAsync();
    if (doctor is null)
        throw new NotFoundException("Doctor not found");

    command.Parameters.Clear();

    command.CommandText = """
        SELECT 1 FROM Appointments
        WHERE IdDoctor = @doctorId
          AND AppointmentDate = @date
          AND Status = 'Scheduled'
    """;

    command.Parameters.AddWithValue("@doctorId", dto.IdDoctor);
    command.Parameters.AddWithValue("@date", dto.AppointmentDate);

    var conflict = await command.ExecuteScalarAsync();
    if (conflict is not null)
        throw new ConflictException("Doctor already has appointment at this time");

    command.Parameters.Clear();


    command.CommandText = """
        INSERT INTO Appointments (IdPatient, IdDoctor, AppointmentDate, Reason, Status)
        VALUES (@p, @d, @date, @reason, 'Scheduled')
    """;

    command.Parameters.AddWithValue("@p", dto.IdPatient);
    command.Parameters.AddWithValue("@d", dto.IdDoctor);
    command.Parameters.AddWithValue("@date", dto.AppointmentDate);
    command.Parameters.AddWithValue("@reason", dto.Reason);

    await command.ExecuteNonQueryAsync();
}



    //----------------------------------------------

    public async Task DeleteAppointment(int id)
    {
        await using var connection = new SqlConnection(configuration.GetConnectionString("DefaultConnection"));
        await using var command = new SqlCommand();

        command.Connection = connection;
        await connection.OpenAsync();

        command.CommandText = """
                                  select Status from Appointments
                                  where IdAppointment = @id
                              """;

        command.Parameters.AddWithValue("@id", id);

        var status = await command.ExecuteScalarAsync();

        if (status is null)
            throw new NotFoundException($"Appointment {id} not found");

        if (status.ToString() == "Completed")
            throw new ConflictException("Cannot delete completed appointment");

        command.Parameters.Clear();

        command.CommandText = """
                                  delete from Appointments
                                  where IdAppointment = @id
                              """;

        command.Parameters.AddWithValue("@id", id);

        await command.ExecuteNonQueryAsync();
    }

    //----------------------------------------------

    public async Task UpdateAppointment(int id, UpdateAppointmentDto dto)
{
      var allowedStatuses = new[] { "Scheduled", "Completed", "Cancelled" };

    if (!allowedStatuses.Contains(dto.Status))
        throw new BadRequestException("Status must be Scheduled, Completed or Cancelled");

    await using var connection =
        new SqlConnection(configuration.GetConnectionString("DefaultConnection"));

    await connection.OpenAsync();

    await using var command = new SqlCommand();
    command.Connection = connection;


    command.CommandText = """
        SELECT Status, AppointmentDate, IdDoctor
        FROM Appointments
        WHERE IdAppointment = @id
    """;

    command.Parameters.AddWithValue("@id", id);

    await using var reader = await command.ExecuteReaderAsync();

    if (!await reader.ReadAsync())
        throw new NotFoundException($"Appointment {id} not found");

    var currentStatus = reader.GetString(0);
    var currentDate = reader.GetDateTime(1);
    var currentDoctor = reader.GetInt32(2);

    await reader.CloseAsync();
    command.Parameters.Clear();


    if (currentStatus == "Completed" &&
        dto.AppointmentDate != currentDate)
    {
        throw new ConflictException("Cannot change appointment date when status is Completed");
    }


    command.CommandText = """SELECT 1 FROM Patients WHERE IdPatient = @id AND IsActive = 1""";
    command.Parameters.AddWithValue("@id", dto.IdPatient);

    var patient = await command.ExecuteScalarAsync();
    if (patient is null)
        throw new NotFoundException("Patient not found");

    command.Parameters.Clear();


    command.CommandText = """SELECT 1 FROM Doctors WHERE IdDoctor = @id AND IsActive = 1""";
    command.Parameters.AddWithValue("@id", dto.IdDoctor);

    var doctor = await command.ExecuteScalarAsync();
    if (doctor is null)
        throw new NotFoundException("Doctor not found");

    command.Parameters.Clear();


    command.CommandText = """
        SELECT 1 FROM Appointments
        WHERE IdDoctor = @doctorId
          AND AppointmentDate = @date
          AND IdAppointment <> @id
          AND Status = 'Scheduled'
    """;

    command.Parameters.AddWithValue("@doctorId", dto.IdDoctor);
    command.Parameters.AddWithValue("@date", dto.AppointmentDate);
    command.Parameters.AddWithValue("@id", id);

    var conflict = await command.ExecuteScalarAsync();

    if (conflict is not null)
        throw new ConflictException("Doctor already has appointment at this time");

    command.Parameters.Clear();

    command.CommandText = """
        UPDATE Appointments
        SET
            IdPatient = @patientId,
            IdDoctor = @doctorId,
            AppointmentDate = @date,
            Status = @status,
            Reason = @reason,
            InternalNotes = @notes
        WHERE IdAppointment = @id
    """;

    command.Parameters.AddWithValue("@patientId", dto.IdPatient);
    command.Parameters.AddWithValue("@doctorId", dto.IdDoctor);
    command.Parameters.AddWithValue("@date", dto.AppointmentDate);
    command.Parameters.AddWithValue("@status", dto.Status);
    command.Parameters.AddWithValue("@reason", dto.Reason);
    command.Parameters.AddWithValue("@notes", (object?)dto.InternalNotes ?? DBNull.Value);
    command.Parameters.AddWithValue("@id", id);

    await command.ExecuteNonQueryAsync();
}
}