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

        // GET: api/Appointments
        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(IEnumerable<Appointment>))]
        public async Task<ActionResult<IEnumerable<Appointment>>> GetAppointments()
        {
            var appointments = await _appointmentRepository.GetAllAsync();
            return Ok(appointments);
        }

        // GET: api/Appointments/5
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

        // POST: api/Appointments
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created, Type = typeof(Appointment))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<Appointment>> PostAppointment(Appointment appointment)
        {
            bool hasConflict = await _appointmentRepository.HasConflictAsync(
                appointment.DoctorId,
                appointment.PatientId,
                appointment.AppointmentDate,
                appointment.AppointmentTime
            );

            if (hasConflict)
            {
                return BadRequest(new { message = "The selected doctor or patient already has an appointment scheduled at this time." });
            }

            int newId = await _appointmentRepository.CreateAsync(appointment);
            appointment.Id = newId;

            return CreatedAtAction(nameof(GetAppointment), new { id = appointment.Id }, appointment);
        }

        // PUT: api/Appointments/5
        [HttpPut("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> PutAppointment(int id, Appointment appointment)
        {
            if (id != appointment.Id)
            {
                return BadRequest(new { message = "Appointment ID mismatch." });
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
                return BadRequest(new { message = "The selected doctor or patient already has an appointment scheduled at this time." });
            }

            var updated = await _appointmentRepository.UpdateAsync(appointment);
            if (!updated)
            {
                return NotFound(new { message = "Appointment not found for update." });
            }

            return NoContent();
        }

        // DELETE: api/Appointments/5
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

        // GET: api/Appointments/occupied-slots?doctorId=1&date=2026-09-20
        [HttpGet("occupied-slots")]
        public async Task<ActionResult<IEnumerable<string>>> GetOccupiedSlots([FromQuery] int doctorId, [FromQuery] DateTime date)
        {
            var slots = await _appointmentRepository.GetOccupiedSlotsAsync(doctorId, date);
            if (slots == null) return Ok(new List<string>());

            var formattedSlots = slots.Select(s =>
                s is TimeSpan ts ? ts.ToString(@"hh\:mm") :
                TimeSpan.TryParse(s.ToString(), out var parsed) ? parsed.ToString(@"hh\:mm") : s.ToString()
            );

            return Ok(formattedSlots);
        }
    }
}