using OrdinacijaAPI.Models;

namespace OrdinacijaAPI.Repositories
{
    public interface IMedicalRecordRepository
    {
        Task<IEnumerable<MedicalRecord>> GetAllAsync();
        Task<MedicalRecord?> GetByIdAsync(int id);
        Task<MedicalRecord?> GetByAppointmentIdAsync(int appointmentId);
        Task<bool> AddAsync(MedicalRecord record);
        Task<IEnumerable<MedicalRecord>> GetByPatientIdAsync(int patientId);
    }
}