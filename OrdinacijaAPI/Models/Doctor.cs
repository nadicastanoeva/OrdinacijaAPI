namespace OrdinacijaAPI.Models
{
    public class Doctor
    {
        public int Id { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Specialty { get; set; } = string.Empty;
        public TimeSpan WorkStartTime { get; set; } = new TimeSpan(8, 0, 0);
        public TimeSpan WorkEndTime { get; set; } = new TimeSpan(16, 0, 0);
        public string WorkDays { get; set; } = "1,2,3,4,5";
        public bool IsDeleted { get; set; }
        public string? Phone { get; set; }
    }
}