using Microsoft.AspNetCore.Mvc;
using OrdinacijaAPI.Models;
using OrdinacijaAPI.Repositories;

namespace OrdinacijaAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Produces("application/json")]
    public class AppointmentsController : ControllerBase
    {
        private readonly IAppointmentRepository _appointmentRepository;
        private readonly INotificationRepository _notificationRepository;
        private readonly IUserRepository _userRepository;

        public AppointmentsController(
            IAppointmentRepository appointmentRepository,
            INotificationRepository notificationRepository,
            IUserRepository userRepository)
        {
            _appointmentRepository = appointmentRepository;
            _notificationRepository = notificationRepository;
            _userRepository = userRepository;
        }

        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(IEnumerable<Appointment>))]
        public async Task<ActionResult<IEnumerable<Appointment>>> GetAppointments()
        {
            var appointments = await _appointmentRepository.GetAllAsync();
            return Ok(appointments ?? new List<Appointment>());
        }

        [HttpGet("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Appointment))]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<Appointment>> GetAppointment(int id)
        {
            var appointment = await _appointmentRepository.GetByIdAsync(id);
            if (appointment == null)
            {
                return NotFound(new { message = "Appointment not found." });
            }
            return Ok(appointment);
        }

        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created, Type = typeof(Appointment))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<Appointment>> PostAppointment([FromBody] Appointment appointment)
        {
            if (appointment == null)
            {
                return BadRequest(new { message = "Invalid appointment data." });
            }

            if (appointment.AppointmentDate.Date < DateTime.Today ||
                (appointment.AppointmentDate.Date == DateTime.Today && appointment.AppointmentTime < DateTime.Now.TimeOfDay))
            {
                return BadRequest(new { message = "Appointment cannot be scheduled in the past." });
            }

            bool hasConflict = await _appointmentRepository.HasConflictAsync(
                appointment.DoctorId,
                appointment.PatientId,
                appointment.AppointmentDate,
                appointment.AppointmentTime
            );

            if (hasConflict)
            {
                return BadRequest(new { message = "An API error occurred or time slot is taken." });
            }

            try
            {
                int newId = await _appointmentRepository.CreateAsync(appointment);
                if (newId <= 0)
                {
                    await NotifyAdminsOfSystemErrorAsync(
                        "Failed to create appointment",
                        $"CreateAsync returned invalid ID for DoctorId={appointment.DoctorId}, PatientId={appointment.PatientId}.",
                        null);
                    return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Failed to create appointment in database." });
                }

                appointment.Id = newId;

                await NotifyAppointmentCreatedAsync(appointment);

                return CreatedAtAction(nameof(GetAppointment), new { id = appointment.Id }, appointment);
            }
            catch (Exception ex)
            {
                Console.WriteLine("=== PostAppointment EXCEPTION ===");
                Console.WriteLine(ex.ToString());
                Console.WriteLine("=================================");

                await NotifyAdminsOfSystemErrorAsync("Appointment creation failed", ex.Message, null);
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An unexpected error occurred while creating the appointment." });
            }
        }

        [HttpPut("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> PutAppointment(int id, [FromBody] Appointment appointment)
        {
            if (appointment == null || id != appointment.Id)
            {
                return BadRequest(new { message = "Appointment ID mismatch or invalid payload." });
            }

            var existing = await _appointmentRepository.GetByIdAsync(id);
            if (existing == null)
            {
                return NotFound(new { message = "Appointment not found for update." });
            }

            bool slotChanged =
                existing.AppointmentDate.Date != appointment.AppointmentDate.Date ||
                existing.AppointmentTime != appointment.AppointmentTime ||
                existing.DoctorId != appointment.DoctorId ||
                existing.PatientId != appointment.PatientId;

            if (appointment.Status != "Canceled" && slotChanged)
            {
                if (appointment.AppointmentDate.Date < DateTime.Today ||
                    (appointment.AppointmentDate.Date == DateTime.Today && appointment.AppointmentTime < DateTime.Now.TimeOfDay))
                {
                    return BadRequest(new { message = "Appointment cannot be scheduled in the past." });
                }

                bool hasConflict = await _appointmentRepository.HasConflictAsync(
                    appointment.DoctorId,
                    appointment.PatientId,
                    appointment.AppointmentDate,
                    appointment.AppointmentTime,
                    ignoreId: id
                );

                if (hasConflict)
                {
                    return BadRequest(new { message = "An API error occurred or time slot is taken." });
                }
            }

            try
            {
                var original = existing;

                var updated = await _appointmentRepository.UpdateAsync(appointment);
                if (!updated)
                {
                    return NotFound(new { message = "Appointment not found for update." });
                }

                if (original != null)
                {
                    bool becameCanceled = original.Status != "Canceled" && appointment.Status == "Canceled";
                    bool rescheduled = !becameCanceled &&
                        (original.AppointmentDate.Date != appointment.AppointmentDate.Date ||
                         original.AppointmentTime != appointment.AppointmentTime ||
                         original.DoctorId != appointment.DoctorId);

                    if (becameCanceled)
                    {
                        await NotifyAppointmentCanceledAsync(appointment);
                    }
                    else if (rescheduled)
                    {
                        await NotifyAppointmentRescheduledAsync(appointment);
                    }
                }

                return NoContent();
            }
            catch (Exception ex)
            {
                Console.WriteLine("=== PutAppointment EXCEPTION ===");
                Console.WriteLine(ex.ToString());
                Console.WriteLine("=================================");

                await NotifyAdminsOfSystemErrorAsync("Appointment update failed", ex.Message, id);
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An unexpected error occurred while updating the appointment." });
            }
        }

        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> DeleteAppointment(int id)
        {
            if (!IsAdministrator())
                return StatusCode(StatusCodes.Status403Forbidden, new { message = "Only administrators can delete appointments." });

            try
            {
                var appointment = await _appointmentRepository.GetByIdAsync(id);
                if (appointment == null)
                {
                    return NotFound(new { message = "Appointment not found for deletion." });
                }

                if (appointment.Status != "Canceled" && appointment.Status != "Completed")
                {
                    return Conflict(new { message = "Only canceled or completed appointments can be deleted." });
                }

                var deleted = await _appointmentRepository.DeleteAsync(id);
                if (!deleted)
                {
                    return NotFound(new { message = "Appointment not found for deletion." });
                }

                return NoContent();
            }
            catch (Exception ex)
            {
                Console.WriteLine("=== DeleteAppointment EXCEPTION ===");
                Console.WriteLine(ex.ToString());
                Console.WriteLine("====================================");

                await NotifyAdminsOfSystemErrorAsync("Appointment deletion failed", ex.Message, id);
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An unexpected error occurred while deleting the appointment." });
            }
        }

        private bool IsAdministrator() =>
    string.Equals(Request.Headers["X-User-Role"].ToString(), Roles.Administrator, StringComparison.OrdinalIgnoreCase);

        [HttpGet("deleted")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(IEnumerable<Appointment>))]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<IEnumerable<Appointment>>> GetDeletedAppointments()
        {
            if (!IsAdministrator())
                return StatusCode(StatusCodes.Status403Forbidden, new { message = "Only administrators can view deleted appointments." });

            var appointments = await _appointmentRepository.GetDeletedAsync();
            return Ok(appointments ?? new List<Appointment>());
        }

        [HttpPost("{id}/restore")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> RestoreAppointment(int id)
        {
            if (!IsAdministrator())
                return StatusCode(StatusCodes.Status403Forbidden, new { message = "Only administrators can restore appointments." });

            var appointment = await _appointmentRepository.GetDeletedByIdAsync(id);
            if (appointment == null)
            {
                return NotFound(new { message = "Deleted appointment not found." });
            }

            if (appointment.Status == "Scheduled" || appointment.Status == "In Progress")
            {
                bool hasConflict = await _appointmentRepository.HasConflictAsync(
                    appointment.DoctorId,
                    appointment.PatientId,
                    appointment.AppointmentDate,
                    appointment.AppointmentTime,
                    id);

                if (hasConflict)
                {
                    return Conflict(new { message = "The time slot is now taken by another appointment." });
                }
            }

            var restored = await _appointmentRepository.RestoreAsync(id);
            if (!restored)
            {
                return NotFound(new { message = "Deleted appointment not found." });
            }

            return NoContent();
        }

        [HttpDelete("{id}/permanent")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> PermanentDeleteAppointment(int id)
        {
            if (!IsAdministrator())
                return StatusCode(StatusCodes.Status403Forbidden, new { message = "Only administrators can permanently delete appointments." });

            var appointment = await _appointmentRepository.GetDeletedByIdAsync(id);
            if (appointment == null)
            {
                return NotFound(new { message = "Appointment must be deleted before it can be permanently removed." });
            }

            var deleted = await _appointmentRepository.PermanentDeleteAsync(id);
            if (!deleted)
            {
                return NotFound(new { message = "Deleted appointment not found." });
            }

            return NoContent();
        }


        [HttpGet("schedule")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(IEnumerable<Appointment>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<IEnumerable<Appointment>>> GetSchedule(
            [FromQuery] int doctorId,
            [FromQuery] DateTime date)
        {
            if (doctorId <= 0)
            {
                return BadRequest(new { message = "A valid doctorId is required." });
            }

            var appointments = await _appointmentRepository.GetByDoctorAndDateAsync(doctorId, date);
            return Ok(appointments ?? new List<Appointment>());
        }

        [HttpGet("occupied-slots")]
        public async Task<ActionResult<IEnumerable<string>>> GetOccupiedSlots(
            [FromQuery] int doctorId,
            [FromQuery] DateTime date,
            [FromQuery] int? ignoreAppointmentId = null)
        {
            var slots = await _appointmentRepository.GetOccupiedSlotsAsync(doctorId, date, ignoreAppointmentId);
            if (slots == null) return Ok(new List<string>());

            var formattedSlots = slots.Select(s =>
                s is TimeSpan ts ? ts.ToString(@"hh\:mm") :
                TimeSpan.TryParse(s.ToString(), out var parsed) ? parsed.ToString(@"hh\:mm") : s.ToString()
            );

            return Ok(formattedSlots);
        }

        private async Task NotifyAppointmentCreatedAsync(Appointment appointment)
        {
            string when = $"{appointment.AppointmentDate:dd.MM.yyyy} at {appointment.AppointmentTime:hh\\:mm}";

            await SafeCreateNotificationAsync(new Notification
            {
                PatientId = appointment.PatientId,
                Title = "New appointment scheduled",
                Message = $"Your appointment is scheduled for {when}.",
                Type = NotificationTypes.Success,
                RelatedAppointmentId = appointment.Id
            });

            await SafeCreateNotificationAsync(new Notification
            {
                DoctorId = appointment.DoctorId,
                Title = "New appointment scheduled",
                Message = $"A new appointment is scheduled for {when}.",
                Type = NotificationTypes.Info,
                RelatedAppointmentId = appointment.Id
            });
        }

        private async Task NotifyAppointmentCanceledAsync(Appointment appointment)
        {
            string when = $"{appointment.AppointmentDate:dd.MM.yyyy} at {appointment.AppointmentTime:hh\\:mm}";

            await SafeCreateNotificationAsync(new Notification
            {
                PatientId = appointment.PatientId,
                Title = "Appointment canceled",
                Message = $"Your appointment scheduled for {when} has been canceled.",
                Type = NotificationTypes.Warning,
                RelatedAppointmentId = appointment.Id
            });

            await SafeCreateNotificationAsync(new Notification
            {
                DoctorId = appointment.DoctorId,
                Title = "Appointment canceled",
                Message = $"The appointment scheduled for {when} has been canceled.",
                Type = NotificationTypes.Warning,
                RelatedAppointmentId = appointment.Id
            });
        }

        private async Task NotifyAppointmentRescheduledAsync(Appointment appointment)
        {
            string when = $"{appointment.AppointmentDate:dd.MM.yyyy} at {appointment.AppointmentTime:hh\\:mm}";

            await SafeCreateNotificationAsync(new Notification
            {
                PatientId = appointment.PatientId,
                Title = "Appointment updated",
                Message = $"Your appointment has been rescheduled for {when}.",
                Type = NotificationTypes.Info,
                RelatedAppointmentId = appointment.Id
            });

            await SafeCreateNotificationAsync(new Notification
            {
                DoctorId = appointment.DoctorId,
                Title = "Appointment updated",
                Message = $"An appointment has been rescheduled for {when}.",
                Type = NotificationTypes.Info,
                RelatedAppointmentId = appointment.Id
            });
        }

        private async Task NotifyAdminsOfSystemErrorAsync(string title, string details, int? relatedAppointmentId)
        {
            try
            {
                var adminIds = await _userRepository.GetAdminUserIdsAsync();
                foreach (var adminId in adminIds)
                {
                    await SafeCreateNotificationAsync(new Notification
                    {
                        UserId = adminId,
                        Title = title,
                        Message = details,
                        Type = NotificationTypes.Error,
                        RelatedAppointmentId = relatedAppointmentId
                    });
                }
            }
            catch
            {
            }
        }

        private async Task SafeCreateNotificationAsync(Notification notification)
        {
            try
            {
                await _notificationRepository.CreateAsync(notification);
            }
            catch
            {
            }
        }
    }
}