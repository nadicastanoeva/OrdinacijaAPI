namespace OrdinacijaAPI.Models
{
    public class CreateReviewDto
    {
        public int AppointmentId { get; set; }
        public int Rating { get; set; }
        public string? Comment { get; set; }
        public bool IsAnonymous { get; set; }
    }
}