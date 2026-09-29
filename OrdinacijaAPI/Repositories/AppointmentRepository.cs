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

                string sql = "SELECT ID, DOCTORID, PATIENTID, APPOINTMENTDATE, APPOINTMENTTIME, STATUS, NOTES FROM APPOINTMENTS WHERE IS_DELETED = 0";

                using (var cmd = new FbCommand(sql, conn))
                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        appointments.Add(MapAppointment(reader));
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

                string sql = "SELECT ID, DOCTORID, PATIENTID, APPOINTMENTDATE, APPOINTMENTTIME, STATUS, NOTES FROM APPOINTMENTS WHERE ID = @Id AND IS_DELETED = 0";

                using (var cmd = new FbCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@Id", id);

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            return MapAppointment(reader);
                        }
                    }
                }
            }

            return null;
        }

        public async Task<bool> HasConflictAsync(int doctorId, int patientId, DateTime date, TimeSpan time, int? ignoreId = null)
        {
            using (var conn = new FbConnection(_connectionString))
            {
                await conn.OpenAsync();

                string sql = @"
                    SELECT COUNT(*) 
                    FROM APPOINTMENTS 
                    WHERE (DOCTORID = @DoctorId OR PATIENTID = @PatientId)
                      AND APPOINTMENTDATE = @AppointmentDate
                      AND APPOINTMENTTIME = @AppointmentTime
                      AND STATUS IN ('Scheduled', 'In Progress')
                      AND IS_DELETED = 0";

                if (ignoreId.HasValue && ignoreId.Value > 0)
                {
                    sql += " AND ID <> @IgnoreId";
                }

                using (var cmd = new FbCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@DoctorId", doctorId);
                    cmd.Parameters.AddWithValue("@PatientId", patientId);
                    cmd.Parameters.AddWithValue("@AppointmentDate", date.Date);
                    cmd.Parameters.AddWithValue("@AppointmentTime", time);

                    if (ignoreId.HasValue && ignoreId.Value > 0)
                    {
                        cmd.Parameters.AddWithValue("@IgnoreId", ignoreId.Value);
                    }

                    var count = Convert.ToInt32(await cmd.ExecuteScalarAsync());
                    return count > 0;
                }
            }
        }

        public async Task<int> CreateAsync(Appointment appointment)
        {
            using (var conn = new FbConnection(_connectionString))
            {
                await conn.OpenAsync();
                string sql = @"INSERT INTO APPOINTMENTS (DOCTORID, PATIENTID, APPOINTMENTDATE, APPOINTMENTTIME, STATUS, NOTES) 
                             VALUES (@DoctorId, @PatientId, @AppointmentDate, @AppointmentTime, @Status, @Notes)
                             RETURNING ID";

                using (var cmd = new FbCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@DoctorId", appointment.DoctorId);
                    cmd.Parameters.AddWithValue("@PatientId", appointment.PatientId);
                    cmd.Parameters.AddWithValue("@AppointmentDate", appointment.AppointmentDate.Date);
                    cmd.Parameters.AddWithValue("@AppointmentTime", appointment.AppointmentTime);
                    cmd.Parameters.AddWithValue("@Status", appointment.Status);
                    cmd.Parameters.AddWithValue("@Notes", (object?)appointment.Notes ?? DBNull.Value);

                    var newId = await cmd.ExecuteScalarAsync();
                    return Convert.ToInt32(newId);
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
                             WHERE ID = @Id AND IS_DELETED = 0";

                using (var cmd = new FbCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@Id", appointment.Id);
                    cmd.Parameters.AddWithValue("@DoctorId", appointment.DoctorId);
                    cmd.Parameters.AddWithValue("@PatientId", appointment.PatientId);
                    cmd.Parameters.AddWithValue("@AppointmentDate", appointment.AppointmentDate.Date);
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

                using (var transaction = conn.BeginTransaction())
                {
                    try
                    {
                        int rowsAffected;
                        using (var cmd = new FbCommand("UPDATE APPOINTMENTS SET IS_DELETED = 1 WHERE ID = @Id AND IS_DELETED = 0", conn, transaction))
                        {
                            cmd.Parameters.AddWithValue("@Id", id);
                            rowsAffected = await cmd.ExecuteNonQueryAsync();
                        }

                        if (rowsAffected == 0)
                        {
                            transaction.Rollback();
                            return false;
                        }

                        using (var records = new FbCommand("UPDATE MEDICAL_RECORDS SET IS_DELETED = 1 WHERE APPOINTMENT_ID = @Id", conn, transaction))
                        {
                            records.Parameters.AddWithValue("@Id", id);
                            await records.ExecuteNonQueryAsync();
                        }

                        using (var notifications = new FbCommand("UPDATE NOTIFICATIONS SET IS_DELETED = 1 WHERE RELATED_APPOINTMENT_ID = @Id", conn, transaction))
                        {
                            notifications.Parameters.AddWithValue("@Id", id);
                            await notifications.ExecuteNonQueryAsync();
                        }

                        transaction.Commit();
                        return true;
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        public async Task<IEnumerable<TimeSpan>> GetOccupiedSlotsAsync(int doctorId, DateTime date, int? ignoreId = null)
        {
            var occupiedSlots = new List<TimeSpan>();

            using (var conn = new FbConnection(_connectionString))
            {
                await conn.OpenAsync();

                string sql = @"
                    SELECT APPOINTMENTTIME 
                    FROM APPOINTMENTS 
                    WHERE DOCTORID = @DoctorId 
                      AND APPOINTMENTDATE = @AppointmentDate 
                      AND STATUS <> 'Canceled'
                      AND IS_DELETED = 0";

                if (ignoreId.HasValue && ignoreId.Value > 0)
                {
                    sql += " AND ID <> @IgnoreId";
                }

                using (var cmd = new FbCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@DoctorId", doctorId);
                    cmd.Parameters.AddWithValue("@AppointmentDate", date.Date);

                    if (ignoreId.HasValue && ignoreId.Value > 0)
                    {
                        cmd.Parameters.AddWithValue("@IgnoreId", ignoreId.Value);
                    }

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            if (!reader.IsDBNull(0))
                            {
                                occupiedSlots.Add(GetTimeSpanValue(reader.GetValue(0)));
                            }
                        }
                    }
                }
            }

            return occupiedSlots;
        }

        public async Task<bool> IsSlotTakenAsync(int doctorId, DateTime date, TimeSpan time, int? excludeId)
        {
            using (var conn = new FbConnection(_connectionString))
            {
                await conn.OpenAsync();

                string sql = @"
                    SELECT COUNT(*) FROM APPOINTMENTS
                    WHERE DOCTORID = @DoctorId
                      AND APPOINTMENTDATE = @AppointmentDate
                      AND APPOINTMENTTIME = @AppointmentTime
                      AND STATUS <> 'Canceled'
                      AND IS_DELETED = 0";

                if (excludeId.HasValue)
                {
                    sql += " AND ID <> @ExcludeId";
                }

                using (var cmd = new FbCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@DoctorId", doctorId);
                    cmd.Parameters.AddWithValue("@AppointmentDate", date.Date);
                    cmd.Parameters.AddWithValue("@AppointmentTime", time);
                    if (excludeId.HasValue)
                    {
                        cmd.Parameters.AddWithValue("@ExcludeId", excludeId.Value);
                    }

                    var count = Convert.ToInt32(await cmd.ExecuteScalarAsync());
                    return count > 0;
                }
            }
        }

        public async Task<IEnumerable<Appointment>> GetByDoctorAndDateAsync(int doctorId, DateTime date)
        {
            var appointments = new List<Appointment>();

            using (var conn = new FbConnection(_connectionString))
            {
                await conn.OpenAsync();

                string sql = @"SELECT ID, DOCTORID, PATIENTID, APPOINTMENTDATE, APPOINTMENTTIME, STATUS, NOTES
                               FROM APPOINTMENTS
                               WHERE DOCTORID = @DoctorId AND APPOINTMENTDATE = @AppointmentDate AND IS_DELETED = 0
                               ORDER BY APPOINTMENTTIME";

                using (var cmd = new FbCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@DoctorId", doctorId);
                    cmd.Parameters.AddWithValue("@AppointmentDate", date.Date);

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            appointments.Add(MapAppointment(reader));
                        }
                    }
                }
            }

            return appointments;
        }

        public async Task<IEnumerable<Appointment>> GetDeletedAsync()
        {
            var appointments = new List<Appointment>();

            using (var conn = new FbConnection(_connectionString))
            {
                await conn.OpenAsync();

                string sql = "SELECT ID, DOCTORID, PATIENTID, APPOINTMENTDATE, APPOINTMENTTIME, STATUS, NOTES FROM APPOINTMENTS WHERE IS_DELETED = 1 ORDER BY APPOINTMENTDATE DESC, APPOINTMENTTIME DESC";

                using (var cmd = new FbCommand(sql, conn))
                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        appointments.Add(MapAppointment(reader));
                    }
                }
            }

            return appointments;
        }

        public async Task<Appointment?> GetDeletedByIdAsync(int id)
        {
            using (var conn = new FbConnection(_connectionString))
            {
                await conn.OpenAsync();

                string sql = "SELECT ID, DOCTORID, PATIENTID, APPOINTMENTDATE, APPOINTMENTTIME, STATUS, NOTES FROM APPOINTMENTS WHERE ID = @Id AND IS_DELETED = 1";

                using (var cmd = new FbCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@Id", id);

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            return MapAppointment(reader);
                        }
                    }
                }
            }

            return null;
        }

        public async Task<bool> RestoreAsync(int id)
        {
            using (var conn = new FbConnection(_connectionString))
            {
                await conn.OpenAsync();

                using (var transaction = conn.BeginTransaction())
                {
                    try
                    {
                        int rowsAffected;
                        using (var cmd = new FbCommand("UPDATE APPOINTMENTS SET IS_DELETED = 0 WHERE ID = @Id AND IS_DELETED = 1", conn, transaction))
                        {
                            cmd.Parameters.AddWithValue("@Id", id);
                            rowsAffected = await cmd.ExecuteNonQueryAsync();
                        }

                        if (rowsAffected == 0)
                        {
                            transaction.Rollback();
                            return false;
                        }

                        using (var records = new FbCommand("UPDATE MEDICAL_RECORDS SET IS_DELETED = 0 WHERE APPOINTMENT_ID = @Id", conn, transaction))
                        {
                            records.Parameters.AddWithValue("@Id", id);
                            await records.ExecuteNonQueryAsync();
                        }

                        using (var notifications = new FbCommand("UPDATE NOTIFICATIONS SET IS_DELETED = 0 WHERE RELATED_APPOINTMENT_ID = @Id", conn, transaction))
                        {
                            notifications.Parameters.AddWithValue("@Id", id);
                            await notifications.ExecuteNonQueryAsync();
                        }

                        transaction.Commit();
                        return true;
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        public async Task<bool> PermanentDeleteAsync(int id)
        {
            using (var conn = new FbConnection(_connectionString))
            {
                await conn.OpenAsync();

                using (var transaction = conn.BeginTransaction())
                {
                    try
                    {
                        using (var notifications = new FbCommand("DELETE FROM NOTIFICATIONS WHERE RELATED_APPOINTMENT_ID = @Id", conn, transaction))
                        {
                            notifications.Parameters.AddWithValue("@Id", id);
                            await notifications.ExecuteNonQueryAsync();
                        }

                        using (var records = new FbCommand("DELETE FROM MEDICAL_RECORDS WHERE APPOINTMENT_ID = @Id", conn, transaction))
                        {
                            records.Parameters.AddWithValue("@Id", id);
                            await records.ExecuteNonQueryAsync();
                        }

                        int rowsAffected;
                        using (var cmd = new FbCommand("DELETE FROM APPOINTMENTS WHERE ID = @Id AND IS_DELETED = 1", conn, transaction))
                        {
                            cmd.Parameters.AddWithValue("@Id", id);
                            rowsAffected = await cmd.ExecuteNonQueryAsync();
                        }

                        if (rowsAffected == 0)
                        {
                            transaction.Rollback();
                            return false;
                        }

                        transaction.Commit();
                        return true;
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        private static Appointment MapAppointment(FbDataReader reader)
        {
            return new Appointment
            {
                Id = reader.GetInt32(0),
                DoctorId = reader.IsDBNull(1) ? 0 : reader.GetInt32(1),
                PatientId = reader.IsDBNull(2) ? 0 : reader.GetInt32(2),
                AppointmentDate = reader.IsDBNull(3) ? DateTime.MinValue : reader.GetDateTime(3),
                AppointmentTime = reader.IsDBNull(4) ? TimeSpan.Zero : GetTimeSpanValue(reader.GetValue(4)),
                Status = reader.IsDBNull(5) ? string.Empty : reader.GetString(5),
                Notes = reader.IsDBNull(6) ? null : reader.GetString(6)
            };
        }

        private static TimeSpan GetTimeSpanValue(object dbValue)
        {
            if (dbValue is TimeSpan ts) return ts;
            if (dbValue is DateTime dt) return dt.TimeOfDay;
            if (TimeSpan.TryParse(dbValue?.ToString(), out var parsed)) return parsed;
            return TimeSpan.Zero;
        }
    }
}