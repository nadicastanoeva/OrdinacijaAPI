using Microsoft.AspNetCore.Mvc;
using OrdinacijaAPI.Models;
using OrdinacijaAPI.Repositories;

namespace OrdinacijaAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Produces("application/json")]
    public class MedicalRecordController : ControllerBase
    {
        private readonly IMedicalRecordRepository _medicalRecordRepository;
        private readonly IAppointmentRepository _appointmentRepository;

        public MedicalRecordController(
            IMedicalRecordRepository medicalRecordRepository,
            IAppointmentRepository appointmentRepository)
        {
            _medicalRecordRepository = medicalRecordRepository;
            _appointmentRepository = appointmentRepository;
        }

        // GET: api/MedicalRecord
        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(IEnumerable<MedicalRecord>))]
        public async Task<IActionResult> GetAll()
        {
            var records = await _medicalRecordRepository.GetAllAsync();
            return Ok(records);
        }

        // GET: api/MedicalRecord/5
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var record = await _medicalRecordRepository.GetByIdAsync(id);
            if (record == null) return NotFound();
            return Ok(record);
        }

        // GET: api/MedicalRecord/appointment/5
        [HttpGet("appointment/{appointmentId}")]
        public async Task<IActionResult> GetByAppointmentId(int appointmentId)
        {
            var record = await _medicalRecordRepository.GetByAppointmentIdAsync(appointmentId);
            if (record == null) return NotFound();
            return Ok(record);
        }

        // POST: api/MedicalRecord
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] MedicalRecord model)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var success = await _medicalRecordRepository.AddAsync(model);
            if (success)
            {
                // da se azurira terminot i statusot vo completed
                var appointment = await _appointmentRepository.GetByIdAsync(model.AppointmentId);
                if (appointment != null)
                {
                    appointment.Status = "Completed";
                    await _appointmentRepository.UpdateAsync(appointment);
                }

                return Ok(new { message = "Medical record saved successfully and appointment completed." });
            }

            return BadRequest("Failed to save medical record.");
        }

        [HttpGet("patient/{patientId}")]
        public async Task<IActionResult> GetByPatientId(int patientId)
        {
            var records = await _medicalRecordRepository.GetByPatientIdAsync(patientId);
            return Ok(records);
        }

        private bool IsAdministrator() =>
    string.Equals(Request.Headers["X-User-Role"].ToString(), Roles.Administrator, StringComparison.OrdinalIgnoreCase);

        [HttpGet("deleted")]
        public async Task<IActionResult> GetDeleted()
        {
            if (!IsAdministrator())
                return StatusCode(StatusCodes.Status403Forbidden, new { message = "Only administrators can view deleted medical records." });

            return Ok(await _medicalRecordRepository.GetDeletedAsync());
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> SoftDelete(int id)
        {
            if (!IsAdministrator())
                return StatusCode(StatusCodes.Status403Forbidden, new { message = "Only administrators can delete medical records." });

            var deleted = await _medicalRecordRepository.SoftDeleteAsync(id);
            if (!deleted) return NotFound(new { message = "Medical record not found." });
            return NoContent();
        }

        [HttpPost("{id}/restore")]
        public async Task<IActionResult> Restore(int id)
        {
            if (!IsAdministrator())
                return StatusCode(StatusCodes.Status403Forbidden, new { message = "Only administrators can restore medical records." });

            var restored = await _medicalRecordRepository.RestoreAsync(id);
            if (!restored) return NotFound(new { message = "Deleted record not found, or its appointment is still deleted." });
            return NoContent();
        }

        [HttpDelete("{id}/permanent")]
        public async Task<IActionResult> PermanentDelete(int id)
        {
            if (!IsAdministrator())
                return StatusCode(StatusCodes.Status403Forbidden, new { message = "Only administrators can permanently delete medical records." });

            var deleted = await _medicalRecordRepository.PermanentDeleteAsync(id);
            if (!deleted) return NotFound(new { message = "Medical record must be deleted before it can be permanently removed." });
            return NoContent();
        }
    }
}