namespace OrdinacijaAPI.Models
{
    public class Review
    {
        public int Id { get; set; }
        public int AppointmentId { get; set; }
        public string PatientId { get; set; } = string.Empty;
        public string DoctorId { get; set; } = string.Empty;
        public int Rating { get; set; }
        public string? Comment { get; set; }
        public bool IsAnonymous { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}