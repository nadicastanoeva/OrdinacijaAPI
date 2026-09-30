namespace OrdinacijaAPI.Models
{
    public class PublicDoctor
    {
        public string Name { get; set; } = string.Empty;
        public string Specialty { get; set; } = string.Empty;
    }

    public class PublicStats
    {
        public int TotalPatients { get; set; }
        public int TotalDoctors { get; set; }
        public int CompletedAppointments { get; set; }
        public int AppointmentsThisMonth { get; set; }
        public double AveragePerDay { get; set; }
        public List<LabelCount> TopSpecialties { get; set; } = new();
        public List<LabelCount> Monthly { get; set; } = new();
        public List<PublicDoctor> Doctors { get; set; } = new();
    }
}