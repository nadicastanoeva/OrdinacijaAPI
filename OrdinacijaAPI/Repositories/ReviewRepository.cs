using FirebirdSql.Data.FirebirdClient;
using OrdinacijaAPI.Models;

namespace OrdinacijaAPI.Repositories
{
    public class ReviewRepository : IReviewRepository
    {
        private readonly string _connectionString;

        public ReviewRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? configuration.GetConnectionString("FirebirdConnection")
                ?? string.Empty;
        }

        public async Task<bool> HasReviewForAppointmentAsync(int appointmentId)
        {
            using var connection = new FbConnection(_connectionString);
            await connection.OpenAsync();

            string query = "SELECT COUNT(1) FROM REVIEWS WHERE APPOINTMENT_ID = @AppointmentId";
            using var command = new FbCommand(query, connection);
            command.Parameters.AddWithValue("@AppointmentId", appointmentId);

            var count = Convert.ToInt32(await command.ExecuteScalarAsync());
            return count > 0;
        }

        public async Task<Review> AddReviewAsync(Review review)
        {
            using var connection = new FbConnection(_connectionString);
            await connection.OpenAsync();

            string query = @"
                INSERT INTO REVIEWS (APPOINTMENT_ID, PATIENT_ID, DOCTOR_ID, RATING, COMMENT, IS_ANONYMOUS, CREATED_AT)
                VALUES (@AppointmentId, @PatientId, @DoctorId, @Rating, @Comment, @IsAnonymous, @CreatedAt)
                RETURNING ID;";

            using var command = new FbCommand(query, connection);
            command.Parameters.AddWithValue("@AppointmentId", review.AppointmentId);
            command.Parameters.AddWithValue("@PatientId", review.PatientId);
            command.Parameters.AddWithValue("@DoctorId", review.DoctorId);
            command.Parameters.AddWithValue("@Rating", review.Rating);
            command.Parameters.AddWithValue("@Comment", (object?)review.Comment ?? DBNull.Value);
            command.Parameters.AddWithValue("@IsAnonymous", review.IsAnonymous);
            command.Parameters.AddWithValue("@CreatedAt", review.CreatedAt);

            var generatedId = await command.ExecuteScalarAsync();
            if (generatedId != null)
            {
                review.Id = Convert.ToInt32(generatedId);
            }

            return review;
        }

        public async Task<IEnumerable<ReviewResponseDto>> GetReviewsByDoctorIdAsync(string doctorId)
        {
            var reviews = new List<ReviewResponseDto>();

            using var connection = new FbConnection(_connectionString);
            await connection.OpenAsync();

            string query = @"
                SELECT r.ID, r.APPOINTMENT_ID, r.DOCTOR_ID, r.RATING, r.COMMENT, r.IS_ANONYMOUS, r.CREATED_AT,
                       CASE WHEN r.IS_ANONYMOUS = TRUE THEN 'Anonymous Patient' ELSE COALESCE(p.FIRSTNAME || ' ' || p.LASTNAME, 'Patient') END AS PATIENTNAME
                FROM REVIEWS r
                LEFT JOIN PATIENTS p ON r.PATIENT_ID = p.ID
                WHERE r.DOCTOR_ID = @DoctorId
                ORDER BY r.CREATED_AT DESC";

            using var command = new FbCommand(query, connection);
            command.Parameters.AddWithValue("@DoctorId", doctorId);

            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                reviews.Add(new ReviewResponseDto
                {
                    Id = reader.GetInt32(0),
                    AppointmentId = reader.GetInt32(1),
                    DoctorId = reader.GetString(2),
                    Rating = reader.GetInt32(3),
                    Comment = reader.IsDBNull(4) ? null : reader.GetString(4),
                    IsAnonymous = reader.GetBoolean(5),
                    CreatedAt = reader.GetDateTime(6),
                    PatientName = reader.IsDBNull(7) ? "Anonymous Patient" : reader.GetString(7)
                });
            }

            return reviews;
        }

        public async Task<DoctorRatingSummaryDto> GetDoctorRatingSummaryAsync(string doctorId)
        {
            var reviews = (await GetReviewsByDoctorIdAsync(doctorId)).ToList();
            double average = reviews.Any() ? reviews.Average(r => r.Rating) : 0.0;

            return new DoctorRatingSummaryDto
            {
                DoctorId = doctorId,
                AverageRating = Math.Round(average, 1),
                TotalReviews = reviews.Count,
                Reviews = reviews
            };
        }
    }
}