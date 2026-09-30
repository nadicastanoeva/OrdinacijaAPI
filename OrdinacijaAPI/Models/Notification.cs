namespace OrdinacijaAPI.Models
{
    public static class NotificationTypes
    {
        public const string Info = "Info";
        public const string Warning = "Warning";
        public const string Success = "Success";
        public const string Error = "Error";
    }

    public class Notification
    {
        public int Id { get; set; }
        public int? UserId { get; set; }
        public int? PatientId { get; set; }
        public int? DoctorId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string Type { get; set; } = NotificationTypes.Info;
        public bool IsRead { get; set; }
        public DateTime CreatedAt { get; set; }
        public int? RelatedAppointmentId { get; set; }
        public DateTime? DeletedAt { get; set; }
    }
}