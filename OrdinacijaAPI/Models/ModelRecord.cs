namespace OrdinacijaAPI.Models
{
    public class MedicalRecord
    {
        public int Id { get; set; }
        public int AppointmentId { get; set; }
        public int PatientId { get; set; }
        public int DoctorId { get; set; }
        public string Anamnesis { get; set; } = string.Empty;
        public string Diagnosis { get; set; } = string.Empty;
        public string Therapy { get; set; } = string.Empty;
        public DateTime RecordDate { get; set; } = DateTime.Now;
    }
}