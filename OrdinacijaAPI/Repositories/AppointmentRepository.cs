using FirebirdSql.Data.FirebirdClient;
using OrdinacijaAPI.Models;

namespace OrdinacijaAPI.Repositories
{
    public class AppointmentRepository : IAppointmentRepository
    {
        private readonly string _connectionString;

        public AppointmentRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("FirebirdConnection")!;
        }

        public async Task<IEnumerable<Appointment>> GetAllAsync()
        {
            var appointments = new List<Appointment>();

            using (var conn = new FbConnection(_connectionString))
            {
                await conn.OpenAsync();

                string sql = "SELECT ID, DOCTORID, PATIENTID, APPOINTMENTDATE, APPOINTMENTTIME, STATUS, NOTES FROM APPOINTMENTS";

                using (var cmd = new FbCommand(sql, conn))
                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        appointments.Add(new Appointment
                        {
                            Id = reader.GetInt32(0),
                            DoctorId = reader.IsDBNull(1) ? 0 : reader.GetInt32(1),
                            PatientId = reader.IsDBNull(2) ? 0 : reader.GetInt32(2),
                            AppointmentDate = reader.IsDBNull(3) ? DateTime.MinValue : reader.GetDateTime(3),
                            AppointmentTime = reader.IsDBNull(4) ? TimeSpan.Zero : (TimeSpan)reader.GetValue(4),
                            Status = reader.IsDBNull(5) ? string.Empty : reader.GetString(5),
                            Notes = reader.IsDBNull(6) ? null : reader.GetString(6)
                        });
                    }
                }
            }

            return appointments;
        }

        public async Task<Appointment?> GetByIdAsync(int id)
        {
            using (var conn = new FbConnection(_connectionString))
            {
                await conn.OpenAsync();

                string sql = "SELECT ID, DOCTORID, PATIENTID, APPOINTMENTDATE, APPOINTMENTTIME, STATUS, NOTES FROM APPOINTMENTS WHERE ID = @Id";

                using (var cmd = new FbCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@Id", id);

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            return new Appointment
                            {
                                Id = reader.GetInt32(0),
                                DoctorId = reader.IsDBNull(1) ? 0 : reader.GetInt32(1),
                                PatientId = reader.IsDBNull(2) ? 0 : reader.GetInt32(2),
                                AppointmentDate = reader.IsDBNull(3) ? DateTime.MinValue : reader.GetDateTime(3),
                                AppointmentTime = reader.IsDBNull(4) ? TimeSpan.Zero : (TimeSpan)reader.GetValue(4),
                                Status = reader.IsDBNull(5) ? string.Empty : reader.GetString(5),
                                Notes = reader.IsDBNull(6) ? null : reader.GetString(6)
                            };
                        }
                    }
                }
            }

            return null;
        }

        public async Task<int> CreateAsync(Appointment appointment)
        {
            using (var conn = new FbConnection(_connectionString))
            {
                await conn.OpenAsync();

                string sql = @"INSERT INTO APPOINTMENTS (ID, DOCTORID, PATIENTID, APPOINTMENTDATE, APPOINTMENTTIME, STATUS, NOTES) 
                              VALUES (@Id, @DoctorId, @PatientId, @AppointmentDate, @AppointmentTime, @Status, @Notes)";

                using (var cmd = new FbCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@Id", appointment.Id);
                    cmd.Parameters.AddWithValue("@DoctorId", appointment.DoctorId);
                    cmd.Parameters.AddWithValue("@PatientId", appointment.PatientId);
                    cmd.Parameters.AddWithValue("@AppointmentDate", appointment.AppointmentDate);
                    cmd.Parameters.AddWithValue("@AppointmentTime", appointment.AppointmentTime);
                    cmd.Parameters.AddWithValue("@Status", appointment.Status);
                    cmd.Parameters.AddWithValue("@Notes", (object?)appointment.Notes ?? DBNull.Value);

                    await cmd.ExecuteNonQueryAsync();
                    return appointment.Id;
                }
            }
        }

        public async Task<bool> UpdateAsync(Appointment appointment)
        {
            using (var conn = new FbConnection(_connectionString))
            {
                await conn.OpenAsync();

                string sql = @"UPDATE APPOINTMENTS 
                              SET DOCTORID = @DoctorId, 
                                  PATIENTID = @PatientId, 
                                  APPOINTMENTDATE = @AppointmentDate, 
                                  APPOINTMENTTIME = @AppointmentTime, 
                                  STATUS = @Status, 
                                  NOTES = @Notes 
                              WHERE ID = @Id";

                using (var cmd = new FbCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@Id", appointment.Id);
                    cmd.Parameters.AddWithValue("@DoctorId", appointment.DoctorId);
                    cmd.Parameters.AddWithValue("@PatientId", appointment.PatientId);
                    cmd.Parameters.AddWithValue("@AppointmentDate", appointment.AppointmentDate);
                    cmd.Parameters.AddWithValue("@AppointmentTime", appointment.AppointmentTime);
                    cmd.Parameters.AddWithValue("@Status", appointment.Status);
                    cmd.Parameters.AddWithValue("@Notes", (object?)appointment.Notes ?? DBNull.Value);

                    int rowsAffected = await cmd.ExecuteNonQueryAsync();
                    return rowsAffected > 0;
                }
            }
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using (var conn = new FbConnection(_connectionString))
            {
                await conn.OpenAsync();

                using (var cmd = new FbCommand("DELETE FROM APPOINTMENTS WHERE ID = @Id", conn))
                {
                    cmd.Parameters.AddWithValue("@Id", id);

                    int rowsAffected = await cmd.ExecuteNonQueryAsync();
                    return rowsAffected > 0;
                }
            }
        }
    }
}