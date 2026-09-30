namespace OrdinacijaAPI.Models
{
    public class DoctorRegisterDto
    {
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string? Specialty { get; set; }
        public TimeSpan WorkStartTime { get; set; } = new TimeSpan(8, 0, 0);
        public TimeSpan WorkEndTime { get; set; } = new TimeSpan(16, 0, 0);
        public string? WorkDays { get; set; }
        public string Password { get; set; } = string.Empty;
        public string? Phone { get; set; }
    }
}