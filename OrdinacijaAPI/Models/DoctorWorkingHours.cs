namespace OrdinacijaAPI.Models
{
    public class DoctorWorkingHours
    {
        public int Id { get; set; }
        public int DoctorId { get; set; }
        public DateTime WorkDate { get; set; }
        public TimeSpan? StartTime { get; set; }
        public TimeSpan? EndTime { get; set; }
        public bool IsDayOff { get; set; }
    }
}