using Microsoft.AspNetCore.Mvc;
using OrdinacijaAPI.Models;
using OrdinacijaAPI.Repositories;

namespace OrdinacijaAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Produces("application/json")]
    public class NotificationsController : ControllerBase
    {
        private readonly INotificationRepository _notificationRepository;

        public NotificationsController(INotificationRepository notificationRepository)
        {
            _notificationRepository = notificationRepository;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Notification>>> Get(
            [FromQuery] int? patientId, [FromQuery] int? doctorId, [FromQuery] int? userId)
        {
            if (patientId.HasValue)
                return Ok(await _notificationRepository.GetForPatientAsync(patientId.Value));

            if (doctorId.HasValue)
                return Ok(await _notificationRepository.GetForDoctorAsync(doctorId.Value));

            if (userId.HasValue)
                return Ok(await _notificationRepository.GetForUserAsync(userId.Value));

            return Ok(await _notificationRepository.GetAllAdminNotificationsAsync());
        }

        [HttpGet("unread-count")]
        public async Task<ActionResult<int>> GetUnreadCount(
            [FromQuery] int? userId, [FromQuery] int? patientId, [FromQuery] int? doctorId)
        {
            var count = await _notificationRepository.GetUnreadCountAsync(userId, patientId, doctorId);
            return Ok(count);
        }

        [HttpPost]
        public async Task<ActionResult<Notification>> Post([FromBody] Notification notification)
        {
            if (notification == null || string.IsNullOrWhiteSpace(notification.Title))
            {
                return BadRequest(new { message = "Invalid notification data." });
            }

            int id = await _notificationRepository.CreateAsync(notification);
            notification.Id = id;
            return StatusCode(StatusCodes.Status201Created, notification);
        }

        [HttpPut("{id}/mark-read")]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            var success = await _notificationRepository.MarkAsReadAsync(id);
            if (!success) return NotFound(new { message = "Notification not found." });
            return NoContent();
        }

        [HttpPut("mark-all-read")]
        public async Task<IActionResult> MarkAllAsRead(
            [FromQuery] int? userId, [FromQuery] int? patientId, [FromQuery] int? doctorId)
        {
            await _notificationRepository.MarkAllAsReadAsync(userId, patientId, doctorId);
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var success = await _notificationRepository.SoftDeleteAsync(id);
            if (!success) return NotFound(new { message = "Notification not found." });
            return NoContent();
        }

        private bool IsAdministrator() =>
    string.Equals(Request.Headers["X-User-Role"].ToString(), Roles.Administrator, StringComparison.OrdinalIgnoreCase);

        [HttpGet("deleted")]
        public async Task<ActionResult<IEnumerable<Notification>>> GetDeleted()
        {
            if (!IsAdministrator())
                return StatusCode(StatusCodes.Status403Forbidden, new { message = "Only administrators can view deleted notifications." });

            return Ok(await _notificationRepository.GetDeletedAsync());
        }

        [HttpPost("{id}/restore")]
        public async Task<IActionResult> Restore(int id)
        {
            if (!IsAdministrator())
                return StatusCode(StatusCodes.Status403Forbidden, new { message = "Only administrators can restore notifications." });

            var restored = await _notificationRepository.RestoreAsync(id);
            if (!restored) return NotFound(new { message = "Deleted notification not found." });
            return NoContent();
        }

        [HttpDelete("{id}/permanent")]
        public async Task<IActionResult> PermanentDelete(int id)
        {
            if (!IsAdministrator())
                return StatusCode(StatusCodes.Status403Forbidden, new { message = "Only administrators can permanently delete notifications." });

            var deleted = await _notificationRepository.PermanentDeleteAsync(id);
            if (!deleted) return NotFound(new { message = "Notification must be deleted before it can be permanently removed." });
            return NoContent();
        }
    }
}