using OrdinacijaAPI.Models;

namespace OrdinacijaAPI.Repositories
{
    public interface IDoctorReviewRepository
    {
        Task<int> CreateAsync(DoctorReview review);
        Task<bool> ExistsForAppointmentAsync(int appointmentId);
        Task<DoctorReview?> GetByAppointmentIdAsync(int appointmentId);
        Task<IEnumerable<DoctorReviewDto>> GetByDoctorAsync(int doctorId);
        Task<DoctorRatingSummary> GetSummaryAsync(int doctorId);
        Task<IEnumerable<DoctorRatingSummary>> GetAllSummariesAsync();
        Task<IEnumerable<int>> GetReviewedAppointmentIdsAsync(int patientId);
        Task<bool> SoftDeleteAsync(int id);
    }
}