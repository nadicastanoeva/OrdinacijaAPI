using FirebirdSql.Data.FirebirdClient;
using OrdinacijaAPI.Models;

namespace OrdinacijaAPI.Repositories
{
    public class MedicalRecordRepository : IMedicalRecordRepository
    {
        private readonly string _connectionString;

        public MedicalRecordRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("FirebirdConnection")
                ?? throw new InvalidOperationException("Connection string 'FirebirdConnection' not found.");
        }

        public async Task<MedicalRecord?> GetByIdAsync(int id)
        {
            using var connection = new FbConnection(_connectionString);
            await connection.OpenAsync();

            var query = "SELECT ID, APPOINTMENT_ID, PATIENT_ID, DOCTOR_ID, ANAMNESIS, DIAGNOSIS, THERAPY, RECORD_DATE FROM MEDICAL_RECORDS WHERE ID = @id AND IS_DELETED = 0";
            using var command = new FbCommand(query, connection);
            command.Parameters.AddWithValue("@id", id);

            using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return new MedicalRecord
                {
                    Id = reader.GetInt32(0),
                    AppointmentId = reader.GetInt32(1),
                    PatientId = reader.GetInt32(2),
                    DoctorId = reader.GetInt32(3),
                    Anamnesis = reader.IsDBNull(4) ? "" : reader.GetString(4),
                    Diagnosis = reader.IsDBNull(5) ? "" : reader.GetString(5),
                    Therapy = reader.IsDBNull(6) ? "" : reader.GetString(6),
                    RecordDate = reader.GetDateTime(7)
                };
            }
            return null;
        }

        public async Task<MedicalRecord?> GetByAppointmentIdAsync(int appointmentId)
        {
            using var connection = new FbConnection(_connectionString);
            await connection.OpenAsync();

            var query = "SELECT ID, APPOINTMENT_ID, PATIENT_ID, DOCTOR_ID, ANAMNESIS, DIAGNOSIS, THERAPY, RECORD_DATE FROM MEDICAL_RECORDS WHERE APPOINTMENT_ID = @appointmentId AND IS_DELETED = 0";
            using var command = new FbCommand(query, connection);
            command.Parameters.AddWithValue("@appointmentId", appointmentId);

            using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return new MedicalRecord
                {
                    Id = reader.GetInt32(0),
                    AppointmentId = reader.GetInt32(1),
                    PatientId = reader.GetInt32(2),
                    DoctorId = reader.GetInt32(3),
                    Anamnesis = reader.IsDBNull(4) ? "" : reader.GetString(4),
                    Diagnosis = reader.IsDBNull(5) ? "" : reader.GetString(5),
                    Therapy = reader.IsDBNull(6) ? "" : reader.GetString(6),
                    RecordDate = reader.GetDateTime(7)
                };
            }
            return null;
        }

        public async Task<bool> AddAsync(MedicalRecord record)
        {
            using var connection = new FbConnection(_connectionString);
            await connection.OpenAsync();

            var query = @"INSERT INTO MEDICAL_RECORDS (APPOINTMENT_ID, PATIENT_ID, DOCTOR_ID, ANAMNESIS, DIAGNOSIS, THERAPY, RECORD_DATE) 
                          VALUES (@appointmentId, @patientId, @doctorId, @anamnesis, @diagnosis, @therapy, @recordDate)";
            using var command = new FbCommand(query, connection);
            command.Parameters.AddWithValue("@appointmentId", record.AppointmentId);
            command.Parameters.AddWithValue("@patientId", record.PatientId);
            command.Parameters.AddWithValue("@doctorId", record.DoctorId);
            command.Parameters.AddWithValue("@anamnesis", record.Anamnesis ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@diagnosis", record.Diagnosis ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@therapy", record.Therapy ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@recordDate", DateTime.Now);

            var rowsAffected = await command.ExecuteNonQueryAsync();
            return rowsAffected > 0;
        }

        public async Task<IEnumerable<MedicalRecord>> GetAllAsync()
        {
            var records = new List<MedicalRecord>();
            using var connection = new FbConnection(_connectionString);
            await connection.OpenAsync();

            var query = "SELECT ID, APPOINTMENT_ID, PATIENT_ID, DOCTOR_ID, ANAMNESIS, DIAGNOSIS, THERAPY, RECORD_DATE FROM MEDICAL_RECORDS WHERE IS_DELETED = 0";
            using var command = new FbCommand(query, connection);

            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                records.Add(new MedicalRecord
                {
                    Id = reader.GetInt32(0),
                    AppointmentId = reader.GetInt32(1),
                    PatientId = reader.GetInt32(2),
                    DoctorId = reader.GetInt32(3),
                    Anamnesis = reader.IsDBNull(4) ? "" : reader.GetString(4),
                    Diagnosis = reader.IsDBNull(5) ? "" : reader.GetString(5),
                    Therapy = reader.IsDBNull(6) ? "" : reader.GetString(6),
                    RecordDate = reader.GetDateTime(7)
                });
            }
            return records;
        }

        public async Task<IEnumerable<MedicalRecord>> GetByPatientIdAsync(int patientId)
        {
            var records = new List<MedicalRecord>();
            using var connection = new FbConnection(_connectionString);
            await connection.OpenAsync();

            var query = @"SELECT ID, APPOINTMENT_ID, PATIENT_ID, DOCTOR_ID, ANAMNESIS, DIAGNOSIS, THERAPY, RECORD_DATE 
                  FROM MEDICAL_RECORDS 
                  WHERE PATIENT_ID = @PatientId AND IS_DELETED = 0 
                  ORDER BY RECORD_DATE DESC";

            using var command = new FbCommand(query, connection);
            command.Parameters.AddWithValue("@PatientId", patientId);

            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                records.Add(new MedicalRecord
                {
                    Id = reader.GetInt32(0),
                    AppointmentId = reader.GetInt32(1),
                    PatientId = reader.GetInt32(2),
                    DoctorId = reader.GetInt32(3),
                    Anamnesis = reader.IsDBNull(4) ? "" : reader.GetString(4),
                    Diagnosis = reader.IsDBNull(5) ? "" : reader.GetString(5),
                    Therapy = reader.IsDBNull(6) ? "" : reader.GetString(6),
                    RecordDate = reader.GetDateTime(7)
                });
            }
            return records;
        }

        public async Task<IEnumerable<MedicalRecord>> GetDeletedAsync()
        {
            var records = new List<MedicalRecord>();
            using var connection = new FbConnection(_connectionString);
            await connection.OpenAsync();

            var query = "SELECT ID, APPOINTMENT_ID, PATIENT_ID, DOCTOR_ID, ANAMNESIS, DIAGNOSIS, THERAPY, RECORD_DATE FROM MEDICAL_RECORDS WHERE IS_DELETED = 1 ORDER BY RECORD_DATE DESC";
            using var command = new FbCommand(query, connection);

            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                records.Add(new MedicalRecord
                {
                    Id = reader.GetInt32(0),
                    AppointmentId = reader.GetInt32(1),
                    PatientId = reader.GetInt32(2),
                    DoctorId = reader.GetInt32(3),
                    Anamnesis = reader.IsDBNull(4) ? "" : reader.GetString(4),
                    Diagnosis = reader.IsDBNull(5) ? "" : reader.GetString(5),
                    Therapy = reader.IsDBNull(6) ? "" : reader.GetString(6),
                    RecordDate = reader.GetDateTime(7)
                });
            }
            return records;
        }

        public async Task<bool> SoftDeleteAsync(int id)
        {
            using var connection = new FbConnection(_connectionString);
            await connection.OpenAsync();

            using var command = new FbCommand("UPDATE MEDICAL_RECORDS SET IS_DELETED = 1 WHERE ID = @Id AND IS_DELETED = 0", connection);
            command.Parameters.AddWithValue("@Id", id);
            return await command.ExecuteNonQueryAsync() > 0;
        }

        public async Task<bool> RestoreAsync(int id)
        {
            using var connection = new FbConnection(_connectionString);
            await connection.OpenAsync();

            using var transaction = connection.BeginTransaction();
            try
            {
                // Najdi go terminot na izbrishaniot karton
                int appointmentId;
                using (var find = new FbCommand(
                    "SELECT APPOINTMENT_ID FROM MEDICAL_RECORDS WHERE ID = @Id AND IS_DELETED = 1",
                    connection, transaction))
                {
                    find.Parameters.AddWithValue("@Id", id);
                    var result = await find.ExecuteScalarAsync();
                    if (result == null || result == DBNull.Value)
                    {
                        transaction.Rollback();
                        return false;
                    }
                    appointmentId = Convert.ToInt32(result);
                }

                // Ako terminot e izbrishan, vrati go i nego
                using (var appt = new FbCommand(
                    "UPDATE APPOINTMENTS SET IS_DELETED = 0 WHERE ID = @AppId AND IS_DELETED = 1",
                    connection, transaction))
                {
                    appt.Parameters.AddWithValue("@AppId", appointmentId);
                    await appt.ExecuteNonQueryAsync();
                }

                // Vrati go kartonot
                int rows;
                using (var rec = new FbCommand(
                    "UPDATE MEDICAL_RECORDS SET IS_DELETED = 0 WHERE ID = @Id AND IS_DELETED = 1",
                    connection, transaction))
                {
                    rec.Parameters.AddWithValue("@Id", id);
                    rows = await rec.ExecuteNonQueryAsync();
                }

                transaction.Commit();
                return rows > 0;
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        public async Task<bool> PermanentDeleteAsync(int id)
        {
            using var connection = new FbConnection(_connectionString);
            await connection.OpenAsync();

            using var command = new FbCommand("DELETE FROM MEDICAL_RECORDS WHERE ID = @Id AND IS_DELETED = 1", connection);
            command.Parameters.AddWithValue("@Id", id);
            return await command.ExecuteNonQueryAsync() > 0;
        }
    }
}