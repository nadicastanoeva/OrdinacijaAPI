using OrdinacijaAPI.Models;

namespace OrdinacijaAPI.Repositories
{
    public interface IDoctorWorkingHoursRepository
    {
        Task<IEnumerable<DoctorWorkingHours>> GetByDoctorAndRangeAsync(int doctorId, DateTime fromDate, DateTime toDate);
        Task<DoctorWorkingHours?> GetByDoctorAndDateAsync(int doctorId, DateTime date);
        Task<bool> UpsertAsync(DoctorWorkingHours entry);
        Task<bool> DeleteAsync(int doctorId, DateTime date);
        Task<IEnumerable<DoctorWorkingHours>> GetDeletedAsync(int doctorId);
        Task<bool> RestoreAsync(int id);
        Task<bool> PermanentDeleteAsync(int id);
    }
}