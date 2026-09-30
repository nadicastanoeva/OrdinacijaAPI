using OrdinacijaAPI.Models;

namespace OrdinacijaAPI.Repositories
{
    public interface IPatientRepository
    {
        Task<IEnumerable<Patient>> GetAllAsync();
        Task<Patient?> GetByIdAsync(int id);
        Task<int> CreateAsync(Patient patient);
        Task<bool> UpdateAsync(Patient patient);
        Task<bool> DeleteAsync(int id);
        Task<IEnumerable<Patient>> GetDeletedAsync();
        Task<Patient?> GetDeletedByIdAsync(int id);
        Task<bool> RestoreAsync(int id);
        Task<bool> PermanentDeleteAsync(int id);
        Task<bool> EmbgExistsAsync(string embg, int? excludeId);
        Task<PagedResult<Patient>> GetPagedAsync(string? search, string? sort, bool desc, int page, int pageSize);
    }
}