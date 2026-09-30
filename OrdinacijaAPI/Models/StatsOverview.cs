namespace OrdinacijaAPI.Models
{
    public class LabelCount
    {
        public string Label { get; set; } = string.Empty;
        public int Count { get; set; }
    }

    public class StatsOverview
    {
        public int Doctors { get; set; }
        public int Patients { get; set; }
        public int TotalAppointments { get; set; }
        public int UpcomingAppointments { get; set; }
        public int CompletedAppointments { get; set; }
        public List<LabelCount> Monthly { get; set; } = new();
        public List<LabelCount> Weekly { get; set; } = new();
        public List<LabelCount> BySpecialty { get; set; } = new();
        public List<LabelCount> ByStatus { get; set; } = new();
    }
}