using OrdinacijaAPI.Models;

namespace OrdinacijaAPI.Repositories
{
    public interface IMedicalRecordRepository
    {
        Task<MedicalRecord?> GetByIdAsync(int id);
        Task<MedicalRecord?> GetByAppointmentIdAsync(int appointmentId);
        Task<bool> AddAsync(MedicalRecord record);
    }
}