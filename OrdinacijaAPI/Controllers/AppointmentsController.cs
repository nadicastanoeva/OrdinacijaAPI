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

        public AppointmentsController(IAppointmentRepository appointmentRepository)
        {
            _appointmentRepository = appointmentRepository;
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

            int newId = await _appointmentRepository.CreateAsync(appointment);
            if (newId <= 0)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Failed to create appointment in database." });
            }

            appointment.Id = newId;
            return CreatedAtAction(nameof(GetAppointment), new { id = appointment.Id }, appointment);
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

            var updated = await _appointmentRepository.UpdateAsync(appointment);
            if (!updated)
            {
                return NotFound(new { message = "Appointment not found for update." });
            }

            return NoContent();
        }

        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeleteAppointment(int id)
        {
            var deleted = await _appointmentRepository.DeleteAsync(id);
            if (!deleted)
            {
                return NotFound(new { message = "Appointment not found for deletion." });
            }

            return NoContent();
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
    }
}