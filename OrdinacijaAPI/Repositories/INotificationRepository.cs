using OrdinacijaAPI.Models;

namespace OrdinacijaAPI.Repositories
{
    public interface INotificationRepository
    {
        Task<int> CreateAsync(Notification notification);
        Task<IEnumerable<Notification>> GetForPatientAsync(int patientId);
        Task<IEnumerable<Notification>> GetForDoctorAsync(int doctorId);
        Task<IEnumerable<Notification>> GetForUserAsync(int userId);
        Task<IEnumerable<Notification>> GetAllAdminNotificationsAsync();
        Task<int> GetUnreadCountAsync(int? userId, int? patientId, int? doctorId);
        Task<bool> MarkAsReadAsync(int id);
        Task<bool> MarkAllAsReadAsync(int? userId, int? patientId, int? doctorId);
        Task<bool> SoftDeleteAsync(int id);
        Task<IEnumerable<Notification>> GetDeletedAsync();
        Task<bool> RestoreAsync(int id);
        Task<bool> PermanentDeleteAsync(int id);
    }
}