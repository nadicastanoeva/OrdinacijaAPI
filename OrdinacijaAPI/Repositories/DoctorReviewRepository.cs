using FirebirdSql.Data.FirebirdClient;
using OrdinacijaAPI.Models;

namespace OrdinacijaAPI.Repositories
{
    public class DoctorReviewRepository : IDoctorReviewRepository
    {
        private readonly string _connectionString;

        public DoctorReviewRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("FirebirdConnection")!;
        }

        private static int ToInt(object value) => int.Parse(Convert.ToString(value)!.Trim());

        public async Task<int> CreateAsync(DoctorReview review)
        {
            using var conn = new FbConnection(_connectionString);
            await conn.OpenAsync();

            string sql = @"INSERT INTO REVIEWS
                            (APPOINTMENTID, PATIENTID, DOCTORID, RATING, COMMENT, ISANONYMOUS, ISDELETED, CREATEDAT)
                           VALUES
                            (@AppointmentId, @PatientId, @DoctorId, @Rating, @Comment, @IsAnonymous, FALSE, CURRENT_TIMESTAMP)
                           RETURNING ID";

            using var cmd = new FbCommand(sql, conn);
            cmd.Parameters.AddWithValue("@AppointmentId", review.AppointmentId);
            cmd.Parameters.AddWithValue("@PatientId", review.PatientId.ToString());
            cmd.Parameters.AddWithValue("@DoctorId", review.DoctorId.ToString());
            cmd.Parameters.AddWithValue("@Rating", review.Rating);
            cmd.Parameters.AddWithValue("@Comment", string.IsNullOrWhiteSpace(review.ReviewText) ? DBNull.Value : review.ReviewText.Trim());
            cmd.Parameters.AddWithValue("@IsAnonymous", review.IsAnonymous);

            return Convert.ToInt32(await cmd.ExecuteScalarAsync());
        }

        public async Task<bool> ExistsForAppointmentAsync(int appointmentId)
        {
            using var conn = new FbConnection(_connectionString);
            await conn.OpenAsync();

            using var cmd = new FbCommand("SELECT COUNT(*) FROM REVIEWS WHERE APPOINTMENTID = @AppointmentId", conn);
            cmd.Parameters.AddWithValue("@AppointmentId", appointmentId);
            return Convert.ToInt32(await cmd.ExecuteScalarAsync()) > 0;
        }

        public async Task<DoctorReview?> GetByAppointmentIdAsync(int appointmentId)
        {
            using var conn = new FbConnection(_connectionString);
            await conn.OpenAsync();

            string sql = @"SELECT ID, APPOINTMENTID, DOCTORID, PATIENTID, RATING, COMMENT, ISANONYMOUS, CREATEDAT
                           FROM REVIEWS
                           WHERE APPOINTMENTID = @AppointmentId AND ISDELETED = FALSE";

            using var cmd = new FbCommand(sql, conn);
            cmd.Parameters.AddWithValue("@AppointmentId", appointmentId);

            using var reader = await cmd.ExecuteReaderAsync();
            if (!await reader.ReadAsync()) return null;

            return new DoctorReview
            {
                Id = reader.GetInt32(0),
                AppointmentId = reader.GetInt32(1),
                DoctorId = ToInt(reader.GetValue(2)),
                PatientId = ToInt(reader.GetValue(3)),
                Rating = Convert.ToInt32(reader.GetValue(4)),
                ReviewText = reader.IsDBNull(5) ? null : reader.GetString(5),
                IsAnonymous = reader.GetBoolean(6),
                CreatedAt = reader.GetDateTime(7)
            };
        }

        public async Task<IEnumerable<DoctorReviewDto>> GetByDoctorAsync(int doctorId)
        {
            var list = new List<DoctorReviewDto>();

            using var conn = new FbConnection(_connectionString);
            await conn.OpenAsync();

            string sql = @"SELECT r.ID, r.DOCTORID, r.RATING, r.COMMENT, r.ISANONYMOUS, r.CREATEDAT,
                                  CASE WHEN r.ISANONYMOUS = TRUE THEN NULL ELSE p.FIRSTNAME END,
                                  CASE WHEN r.ISANONYMOUS = TRUE THEN NULL ELSE p.LASTNAME END
                           FROM REVIEWS r
                           LEFT JOIN PATIENTS p ON p.ID = CAST(r.PATIENTID AS INTEGER)
                           WHERE r.DOCTORID = @DoctorId AND r.ISDELETED = FALSE
                           ORDER BY r.CREATEDAT DESC";

            using var cmd = new FbCommand(sql, conn);
            cmd.Parameters.AddWithValue("@DoctorId", doctorId.ToString());

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                string? first = reader.IsDBNull(6) ? null : reader.GetString(6);
                string? last = reader.IsDBNull(7) ? null : reader.GetString(7);
                string? author = string.IsNullOrWhiteSpace(first) && string.IsNullOrWhiteSpace(last)
                    ? null
                    : $"{first} {last}".Trim();

                list.Add(new DoctorReviewDto
                {
                    Id = reader.GetInt32(0),
                    DoctorId = ToInt(reader.GetValue(1)),
                    Rating = Convert.ToInt32(reader.GetValue(2)),
                    ReviewText = reader.IsDBNull(3) ? null : reader.GetString(3),
                    IsAnonymous = reader.GetBoolean(4),
                    CreatedAt = reader.GetDateTime(5).Date,
                    AuthorName = author
                });
            }

            return list;
        }

        public async Task<DoctorRatingSummary> GetSummaryAsync(int doctorId)
        {
            var all = await GetAllSummariesAsync();
            return all.FirstOrDefault(s => s.DoctorId == doctorId) ?? new DoctorRatingSummary { DoctorId = doctorId };
        }

        public async Task<IEnumerable<DoctorRatingSummary>> GetAllSummariesAsync()
        {
            var map = new Dictionary<int, DoctorRatingSummary>();

            using var conn = new FbConnection(_connectionString);
            await conn.OpenAsync();

            using var cmd = new FbCommand(
                "SELECT DOCTORID, RATING, COUNT(*) FROM REVIEWS WHERE ISDELETED = FALSE GROUP BY DOCTORID, RATING", conn);

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                int doctorId = ToInt(reader.GetValue(0));
                int stars = Convert.ToInt32(reader.GetValue(1));
                int count = Convert.ToInt32(reader.GetValue(2));
                if (stars < 1 || stars > 5) continue;

                if (!map.TryGetValue(doctorId, out var s))
                    map[doctorId] = s = new DoctorRatingSummary { DoctorId = doctorId };

                s.Distribution[stars] = count;
            }

            foreach (var s in map.Values)
            {
                s.ReviewCount = s.Distribution.Values.Sum();
                int sum = s.Distribution.Sum(kv => kv.Key * kv.Value);
                s.AverageRating = s.ReviewCount == 0 ? 0 : Math.Round((double)sum / s.ReviewCount, 1);
            }

            return map.Values;
        }

        public async Task<IEnumerable<int>> GetReviewedAppointmentIdsAsync(int patientId)
        {
            var ids = new List<int>();

            using var conn = new FbConnection(_connectionString);
            await conn.OpenAsync();

            using var cmd = new FbCommand("SELECT APPOINTMENTID FROM REVIEWS WHERE PATIENTID = @PatientId", conn);
            cmd.Parameters.AddWithValue("@PatientId", patientId.ToString());

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                ids.Add(reader.GetInt32(0));

            return ids;
        }

        public async Task<bool> SoftDeleteAsync(int id)
        {
            using var conn = new FbConnection(_connectionString);
            await conn.OpenAsync();

            using var cmd = new FbCommand("UPDATE REVIEWS SET ISDELETED = TRUE WHERE ID = @Id AND ISDELETED = FALSE", conn);
            cmd.Parameters.AddWithValue("@Id", id);
            return await cmd.ExecuteNonQueryAsync() > 0;
        }
    }
}