using FirebirdSql.Data.FirebirdClient;
using OrdinacijaAPI.Models;
using System.Text.Json;

namespace OrdinacijaAPI.Repositories
{
    public interface IAuditLogRepository
    {
        Task AddAsync(AuditLogEntry entry);
        Task<AuditLogPage> QueryAsync(AuditLogQuery query);
        Task<string?> GetSnapshotAsync(string entity, string id);
    }

    public class AuditLogRepository : IAuditLogRepository
    {
        private readonly string _connectionString;

        public AuditLogRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("FirebirdConnection")!;
        }

        public async Task AddAsync(AuditLogEntry e)
        {
            const string sql = @"
                INSERT INTO AUDIT_LOG
                    (USER_ID, USERNAME, USER_ROLE, ACTION, ENTITY, ENTITY_ID,
                     HTTP_METHOD, ENDPOINT, STATUS_CODE, IP_ADDRESS, DETAILS)
                VALUES
                    (@UserId, @Username, @UserRole, @Action, @Entity, @EntityId,
                     @HttpMethod, @Endpoint, @StatusCode, @Ip, @Details)";

            using var conn = new FbConnection(_connectionString);
            await conn.OpenAsync();
            using var cmd = new FbCommand(sql, conn);
            cmd.Parameters.AddWithValue("@UserId", (object?)e.UserId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Username", (object?)Trunc(e.Username, 100) ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@UserRole", (object?)Trunc(e.UserRole, 50) ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Action", Trunc(e.Action, 20)!);
            cmd.Parameters.AddWithValue("@Entity", Trunc(e.Entity, 50)!);
            cmd.Parameters.AddWithValue("@EntityId", (object?)Trunc(e.EntityId, 50) ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@HttpMethod", (object?)Trunc(e.HttpMethod, 10) ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Endpoint", (object?)Trunc(e.Endpoint, 300) ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@StatusCode", (object?)e.StatusCode ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Ip", (object?)Trunc(e.IpAddress, 50) ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Details", (object?)Trunc(e.Details, 4000) ?? DBNull.Value);
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task<AuditLogPage> QueryAsync(AuditLogQuery q)
        {
            int page = Math.Max(q.Page, 1);
            int size = Math.Clamp(q.PageSize, 1, 200);

            var where = new List<string>();
            var ps = new List<FbParameter>();

            if (!string.IsNullOrWhiteSpace(q.Entity)) { where.Add("ENTITY = @Entity"); ps.Add(new FbParameter("@Entity", q.Entity)); }
            if (!string.IsNullOrWhiteSpace(q.Action)) { where.Add("ACTION = @Action"); ps.Add(new FbParameter("@Action", q.Action)); }
            if (!string.IsNullOrWhiteSpace(q.Username)) { where.Add("UPPER(USERNAME) LIKE @Username"); ps.Add(new FbParameter("@Username", "%" + q.Username.ToUpperInvariant() + "%")); }
            if (q.From.HasValue) { where.Add("LOG_TIME >= @From"); ps.Add(new FbParameter("@From", q.From.Value.Date)); }
            if (q.To.HasValue) { where.Add("LOG_TIME < @To"); ps.Add(new FbParameter("@To", q.To.Value.Date.AddDays(1))); }

            string whereSql = where.Count > 0 ? "WHERE " + string.Join(" AND ", where) : "";
            var result = new AuditLogPage { Page = page, PageSize = size };

            using var conn = new FbConnection(_connectionString);
            await conn.OpenAsync();

            using (var countCmd = new FbCommand($"SELECT COUNT(*) FROM AUDIT_LOG {whereSql}", conn))
            {
                foreach (var p in ps) countCmd.Parameters.Add(Clone(p));
                result.TotalCount = Convert.ToInt32(await countCmd.ExecuteScalarAsync());
            }

            string sql = $@"
                SELECT ID, LOG_TIME, USER_ID, USERNAME, USER_ROLE, ACTION, ENTITY, ENTITY_ID,
                       HTTP_METHOD, ENDPOINT, STATUS_CODE, IP_ADDRESS, DETAILS
                FROM AUDIT_LOG {whereSql}
                ORDER BY ID DESC
                OFFSET {(page - 1) * size} ROWS FETCH NEXT {size} ROWS ONLY";

            using (var cmd = new FbCommand(sql, conn))
            {
                foreach (var p in ps) cmd.Parameters.Add(Clone(p));
                using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                {
                    result.Items.Add(new AuditLogEntry
                    {
                        Id = r.GetInt32(0),
                        LogTime = r.GetDateTime(1),
                        UserId = r.IsDBNull(2) ? null : r.GetInt32(2),
                        Username = r.IsDBNull(3) ? null : r.GetString(3),
                        UserRole = r.IsDBNull(4) ? null : r.GetString(4),
                        Action = r.GetString(5),
                        Entity = r.GetString(6),
                        EntityId = r.IsDBNull(7) ? null : r.GetString(7),
                        HttpMethod = r.IsDBNull(8) ? null : r.GetString(8),
                        Endpoint = r.IsDBNull(9) ? null : r.GetString(9),
                        StatusCode = r.IsDBNull(10) ? null : r.GetInt32(10),
                        IpAddress = r.IsDBNull(11) ? null : r.GetString(11),
                        Details = r.IsDBNull(12) ? null : r.GetString(12)
                    });
                }
            }

            foreach (var item in result.Items.Where(i => i.Action == "SOFT_DELETE" && i.EntityId != null))
            {
                item.CanRestore = await IsCurrentlyDeletedAsync(item.Entity, item.EntityId!);
            }

            return result;
        }

        private static FbParameter Clone(FbParameter p) => new(p.ParameterName, p.Value);
        private static string? Trunc(string? s, int max) => s == null ? null : (s.Length <= max ? s : s[..max]);

        private static readonly Dictionary<string, string> SnapshotTables = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Patients"] = "PATIENTS",
            ["Doctors"] = "DOCTORS",
            ["Appointments"] = "APPOINTMENTS",
            ["MedicalRecord"] = "MEDICAL_RECORDS",
            ["Notifications"] = "NOTIFICATIONS",
            ["DoctorWorkingHours"] = "DOCTORWORKINGHOURS",
            ["DoctorReviews"] = "REVIEWS"
        };

        private static readonly HashSet<string> RestorableEntities = new(StringComparer.OrdinalIgnoreCase)
{
    "Patients", "Doctors", "Appointments", "MedicalRecord", "Notifications", "DoctorWorkingHours"
};

        public async Task<string?> GetSnapshotAsync(string entity, string id)
        {
            if (!SnapshotTables.TryGetValue(entity, out var table) || !int.TryParse(id, out var key)) return null;

            try
            {
                using var conn = new FbConnection(_connectionString);
                await conn.OpenAsync();
                using var cmd = new FbCommand($"SELECT * FROM {table} WHERE ID = @Id", conn);
                cmd.Parameters.AddWithValue("@Id", key);
                using var reader = await cmd.ExecuteReaderAsync();
                if (!await reader.ReadAsync()) return null;

                var row = new Dictionary<string, object?>();
                for (int i = 0; i < reader.FieldCount; i++)
                {
                    string name = reader.GetName(i);
                    if (name.Contains("PASS", StringComparison.OrdinalIgnoreCase)) continue;
                    row[name] = reader.IsDBNull(i) ? null : reader.GetValue(i);
                }

                return JsonSerializer.Serialize(row);
            }
            catch
            {
                return null;
            }
        }

        private async Task<bool> IsCurrentlyDeletedAsync(string entity, string id)
        {
            if (!RestorableEntities.Contains(entity) || !SnapshotTables.TryGetValue(entity, out var table) || !int.TryParse(id, out var key))
                return false;

            try
            {
                using var conn = new FbConnection(_connectionString);
                await conn.OpenAsync();
                using var cmd = new FbCommand($"SELECT IS_DELETED FROM {table} WHERE ID = @Id", conn);
                cmd.Parameters.AddWithValue("@Id", key);
                var value = await cmd.ExecuteScalarAsync();
                return value != null && value != DBNull.Value && Convert.ToInt32(value) == 1;
            }
            catch
            {
                return false;
            }
        }
    }

}