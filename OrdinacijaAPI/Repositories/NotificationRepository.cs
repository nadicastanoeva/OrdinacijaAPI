using FirebirdSql.Data.FirebirdClient;
using OrdinacijaAPI.Models;

namespace OrdinacijaAPI.Repositories
{
    public class NotificationRepository : INotificationRepository
    {
        private readonly string _connectionString;

        public NotificationRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("FirebirdConnection")!;
        }

        private const string SelectColumns =
                "ID, USER_ID, PATIENT_ID, DOCTOR_ID, TITLE, MESSAGE, TYPE, IS_READ, CREATED_AT, RELATED_APPOINTMENT_ID, DELETED_AT";

        public async Task<int> CreateAsync(Notification notification)
        {
            using var conn = new FbConnection(_connectionString);
            await conn.OpenAsync();

            string sql = @"INSERT INTO NOTIFICATIONS
                            (USER_ID, PATIENT_ID, DOCTOR_ID, TITLE, MESSAGE, TYPE, IS_READ, IS_DELETED, CREATED_AT, RELATED_APPOINTMENT_ID)
                            VALUES
                            (@UserId, @PatientId, @DoctorId, @Title, @Message, @Type, 0, 0, CURRENT_TIMESTAMP, @RelatedAppointmentId)
                            RETURNING ID";

            using var cmd = new FbCommand(sql, conn);
            cmd.Parameters.AddWithValue("@UserId", (object?)notification.UserId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@PatientId", (object?)notification.PatientId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@DoctorId", (object?)notification.DoctorId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Title", notification.Title);
            cmd.Parameters.AddWithValue("@Message", notification.Message);
            cmd.Parameters.AddWithValue("@Type", notification.Type);
            cmd.Parameters.AddWithValue("@RelatedAppointmentId", (object?)notification.RelatedAppointmentId ?? DBNull.Value);

            var newId = await cmd.ExecuteScalarAsync();
            return Convert.ToInt32(newId);
        }

        private static async Task<List<Notification>> ReadListAsync(FbCommand cmd)
        {
            var list = new List<Notification>();
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(new Notification
                {
                    Id = reader.GetInt32(0),
                    UserId = reader.IsDBNull(1) ? null : reader.GetInt32(1),
                    PatientId = reader.IsDBNull(2) ? null : reader.GetInt32(2),
                    DoctorId = reader.IsDBNull(3) ? null : reader.GetInt32(3),
                    Title = reader.IsDBNull(4) ? string.Empty : reader.GetString(4),
                    Message = reader.IsDBNull(5) ? string.Empty : reader.GetString(5),
                    Type = reader.IsDBNull(6) ? "Info" : reader.GetString(6),
                    IsRead = !reader.IsDBNull(7) && reader.GetInt16(7) == 1,
                    CreatedAt = reader.IsDBNull(8) ? DateTime.MinValue : reader.GetDateTime(8),
                    RelatedAppointmentId = reader.IsDBNull(9) ? null : reader.GetInt32(9)
                });
            }
            return list;
        }

        public async Task<IEnumerable<Notification>> GetForPatientAsync(int patientId)
        {
            using var conn = new FbConnection(_connectionString);
            await conn.OpenAsync();

            string sql = $@"SELECT {SelectColumns} FROM NOTIFICATIONS
                             WHERE PATIENT_ID = @PatientId AND IS_DELETED = 0
                             ORDER BY CREATED_AT DESC";
            using var cmd = new FbCommand(sql, conn);
            cmd.Parameters.AddWithValue("@PatientId", patientId);
            return await ReadListAsync(cmd);
        }

        public async Task<IEnumerable<Notification>> GetForDoctorAsync(int doctorId)
        {
            using var conn = new FbConnection(_connectionString);
            await conn.OpenAsync();

            string sql = $@"SELECT {SelectColumns} FROM NOTIFICATIONS
                             WHERE DOCTOR_ID = @DoctorId AND IS_DELETED = 0
                             ORDER BY CREATED_AT DESC";
            using var cmd = new FbCommand(sql, conn);
            cmd.Parameters.AddWithValue("@DoctorId", doctorId);
            return await ReadListAsync(cmd);
        }

        public async Task<IEnumerable<Notification>> GetForUserAsync(int userId)
        {
            using var conn = new FbConnection(_connectionString);
            await conn.OpenAsync();

            string sql = $@"SELECT {SelectColumns} FROM NOTIFICATIONS
                             WHERE USER_ID = @UserId AND IS_DELETED = 0
                             ORDER BY CREATED_AT DESC";
            using var cmd = new FbCommand(sql, conn);
            cmd.Parameters.AddWithValue("@UserId", userId);
            return await ReadListAsync(cmd);
        }

        public async Task<IEnumerable<Notification>> GetAllAdminNotificationsAsync()
        {
            using var conn = new FbConnection(_connectionString);
            await conn.OpenAsync();

            // Admin sees: system notifications (USER_ID set) across all admins, aggregated by content
            string sql = $@"SELECT {SelectColumns} FROM NOTIFICATIONS
                             WHERE USER_ID IS NOT NULL AND IS_DELETED = 0
                             ORDER BY CREATED_AT DESC";
            using var cmd = new FbCommand(sql, conn);
            return await ReadListAsync(cmd);
        }

        public async Task<int> GetUnreadCountAsync(int? userId, int? patientId, int? doctorId)
        {
            using var conn = new FbConnection(_connectionString);
            await conn.OpenAsync();

            string sql = @"SELECT COUNT(*) FROM NOTIFICATIONS
                            WHERE IS_READ = 0 AND IS_DELETED = 0
                            AND ((@UserId IS NOT NULL AND USER_ID = @UserId)
                                 OR (@PatientId IS NOT NULL AND PATIENT_ID = @PatientId)
                                 OR (@DoctorId IS NOT NULL AND DOCTOR_ID = @DoctorId))";

            using var cmd = new FbCommand(sql, conn);
            cmd.Parameters.AddWithValue("@UserId", (object?)userId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@PatientId", (object?)patientId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@DoctorId", (object?)doctorId ?? DBNull.Value);

            return Convert.ToInt32(await cmd.ExecuteScalarAsync());
        }

        public async Task<bool> MarkAsReadAsync(int id)
        {
            using var conn = new FbConnection(_connectionString);
            await conn.OpenAsync();

            using var cmd = new FbCommand("UPDATE NOTIFICATIONS SET IS_READ = 1 WHERE ID = @Id", conn);
            cmd.Parameters.AddWithValue("@Id", id);
            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        public async Task<bool> MarkAllAsReadAsync(int? userId, int? patientId, int? doctorId)
        {
            using var conn = new FbConnection(_connectionString);
            await conn.OpenAsync();

            string sql = @"UPDATE NOTIFICATIONS SET IS_READ = 1
                            WHERE IS_READ = 0 AND IS_DELETED = 0
                            AND ((@UserId IS NOT NULL AND USER_ID = @UserId)
                                 OR (@PatientId IS NOT NULL AND PATIENT_ID = @PatientId)
                                 OR (@DoctorId IS NOT NULL AND DOCTOR_ID = @DoctorId))";

            using var cmd = new FbCommand(sql, conn);
            cmd.Parameters.AddWithValue("@UserId", (object?)userId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@PatientId", (object?)patientId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@DoctorId", (object?)doctorId ?? DBNull.Value);

            await cmd.ExecuteNonQueryAsync();
            return true;
        }

        public async Task<bool> SoftDeleteAsync(int id)
        {
            using var conn = new FbConnection(_connectionString);
            await conn.OpenAsync();

            using var cmd = new FbCommand("UPDATE NOTIFICATIONS SET IS_DELETED = 1, DELETED_AT = CURRENT_TIMESTAMP WHERE ID = @Id AND IS_DELETED = 0", conn);
            cmd.Parameters.AddWithValue("@Id", id);
            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        public async Task<IEnumerable<Notification>> GetDeletedAsync()
        {
            using var conn = new FbConnection(_connectionString);
            await conn.OpenAsync();

            string sql = $@"SELECT {SelectColumns} FROM NOTIFICATIONS
                    WHERE IS_DELETED = 1
                    ORDER BY DELETED_AT DESC NULLS LAST, CREATED_AT DESC";
            using var cmd = new FbCommand(sql, conn);
            return await ReadListAsync(cmd);
        }

        public async Task<bool> RestoreAsync(int id)
        {
            using var conn = new FbConnection(_connectionString);
            await conn.OpenAsync();

            using var cmd = new FbCommand("UPDATE NOTIFICATIONS SET IS_DELETED = 0, DELETED_AT = NULL WHERE ID = @Id AND IS_DELETED = 1", conn);
            cmd.Parameters.AddWithValue("@Id", id);
            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        public async Task<bool> PermanentDeleteAsync(int id)
        {
            using var conn = new FbConnection(_connectionString);
            await conn.OpenAsync();

            using var cmd = new FbCommand("DELETE FROM NOTIFICATIONS WHERE ID = @Id AND IS_DELETED = 1", conn);
            cmd.Parameters.AddWithValue("@Id", id);
            return await cmd.ExecuteNonQueryAsync() > 0;
        }
    }
}