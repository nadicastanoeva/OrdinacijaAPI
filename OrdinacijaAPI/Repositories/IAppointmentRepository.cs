using OrdinacijaAPI.Models;

namespace OrdinacijaAPI.Repositories
{
    public interface IAppointmentRepository
    {
        Task<IEnumerable<Appointment>> GetAllAsync();
        Task<Appointment?> GetByIdAsync(int id);
        Task<int> CreateAsync(Appointment appointment);
        Task<bool> UpdateAsync(Appointment appointment);
        Task<bool> DeleteAsync(int id);
        Task<bool> HasConflictAsync(int doctorId, int patientId, DateTime date, TimeSpan time, int? ignoreId = null);
        Task<IEnumerable<TimeSpan>> GetOccupiedSlotsAsync(int doctorId, DateTime date, int? ignoreId = null);
        Task<bool> IsSlotTakenAsync(int doctorId, DateTime date, TimeSpan time, int? excludeId);
        Task<IEnumerable<Appointment>> GetByDoctorAndDateAsync(int doctorId, DateTime date);
        Task<IEnumerable<Appointment>> GetDeletedAsync();
        Task<Appointment?> GetDeletedByIdAsync(int id);
        Task<bool> RestoreAsync(int id);
        Task<bool> PermanentDeleteAsync(int id);
    }
}