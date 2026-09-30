using System.ComponentModel.DataAnnotations;

namespace OrdinacijaAPI.Models
{
    public class DoctorReview
    {
        public int Id { get; set; }
        public int AppointmentId { get; set; }
        public int DoctorId { get; set; }
        public int PatientId { get; set; }
        public int Rating { get; set; }
        public string? ReviewText { get; set; }
        public bool IsAnonymous { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class DoctorReviewCreateDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Invalid appointment.")]
        public int AppointmentId { get; set; }

        [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5.")]
        public int Rating { get; set; }

        [StringLength(1000, ErrorMessage = "Review cannot exceed 1000 characters.")]
        public string? ReviewText { get; set; }

        public bool IsAnonymous { get; set; }
    }

    public class DoctorReviewDto
    {
        public int Id { get; set; }
        public int DoctorId { get; set; }
        public int Rating { get; set; }
        public string? ReviewText { get; set; }
        public bool IsAnonymous { get; set; }
        public string? AuthorName { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class DoctorRatingSummary
    {
        public int DoctorId { get; set; }
        public int ReviewCount { get; set; }
        public double AverageRating { get; set; }
        public Dictionary<int, int> Distribution { get; set; } = new() { [1] = 0, [2] = 0, [3] = 0, [4] = 0, [5] = 0 };
    }
}