namespace OrdinacijaAPI.Models
{
    public class ReviewResponseDto
    {
        public int Id { get; set; }
        public int AppointmentId { get; set; }
        public string DoctorId { get; set; } = string.Empty;
        public string PatientName { get; set; } = string.Empty;
        public int Rating { get; set; }
        public string? Comment { get; set; }
        public bool IsAnonymous { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class DoctorRatingSummaryDto
    {
        public string DoctorId { get; set; } = string.Empty;
        public double AverageRating { get; set; }
        public int TotalReviews { get; set; }
        public List<ReviewResponseDto> Reviews { get; set; } = new();
    }
}