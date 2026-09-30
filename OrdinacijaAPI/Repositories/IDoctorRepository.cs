using OrdinacijaAPI.Models;

namespace OrdinacijaAPI.Repositories
{
    public interface IDoctorRepository
    {
        Task<IEnumerable<Doctor>> GetAllAsync();
        Task<Doctor?> GetByIdAsync(int id);
        Task<int> CreateAsync(Doctor doctor);
        Task<bool> UpdateAsync(Doctor doctor);
        Task<bool> DeleteAsync(Doctor doctor);
        Task<IEnumerable<Doctor>> GetDeletedAsync();
        Task<Doctor?> GetDeletedByIdAsync(int id);
        Task<bool> RestoreAsync(int id);
        Task<bool> PermanentDeleteAsync(int id);
        Task<PagedResult<Doctor>> GetPagedAsync(string? search, string? sort, bool desc, int page, int pageSize);
    }
}