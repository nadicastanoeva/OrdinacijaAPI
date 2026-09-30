using OrdinacijaAPI.Models;

namespace OrdinacijaAPI.Repositories
{
    public interface IReviewRepository
    {
        Task<bool> HasReviewForAppointmentAsync(int appointmentId);
        Task<Review> AddReviewAsync(Review review);
        Task<IEnumerable<ReviewResponseDto>> GetReviewsByDoctorIdAsync(string doctorId);
        Task<DoctorRatingSummaryDto> GetDoctorRatingSummaryAsync(string doctorId);
    }
}