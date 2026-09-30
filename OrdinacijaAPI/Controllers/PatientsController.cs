using Microsoft.AspNetCore.Mvc;
using OrdinacijaAPI.Models;
using OrdinacijaAPI.Repositories;

namespace OrdinacijaAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Produces("application/json")]
    public class PatientsController : ControllerBase
    {
        private readonly IPatientRepository _patientRepository;

        public PatientsController(IPatientRepository patientRepository)
        {
            _patientRepository = patientRepository;
        }

        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(IEnumerable<Patient>))]
        public async Task<ActionResult<IEnumerable<Patient>>> GetPatients()
        {
            var patients = await _patientRepository.GetAllAsync();
            return Ok(patients);
        }
        [HttpGet("paged")]
        public async Task<ActionResult<PagedResult<Patient>>> GetPaged(
            [FromQuery] string? search, [FromQuery] string? sort, [FromQuery] bool desc,
            [FromQuery] int page = 1, [FromQuery] int pageSize = 10)
        {
            return Ok(await _patientRepository.GetPagedAsync(search, sort, desc, page, pageSize));
        }

        [HttpGet("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Patient))]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<Patient>> GetPatient(int id)
        {
            var patient = await _patientRepository.GetByIdAsync(id);
            if (patient == null)
            {
                return NotFound();
            }
            return Ok(patient);
        }

        [HttpGet("check-embg")]
        public async Task<IActionResult> CheckEmbg([FromQuery] string embg, [FromQuery] int? excludeId)
        {
            bool exists = await _patientRepository.EmbgExistsAsync(embg, excludeId);
            return Ok(new { exists });
        }

        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created, Type = typeof(Patient))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<Patient>> PostPatient(Patient patient)
        {
            if (await _patientRepository.EmbgExistsAsync(patient.Embg, null))
            {
                return BadRequest(new { message = "A patient with this EMBG already exists." });
            }

            int newId = await _patientRepository.CreateAsync(patient);
            patient.Id = newId;

            return CreatedAtAction(nameof(GetPatient), new { id = patient.Id }, patient);
        }

        [HttpPut("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> PutPatient(int id, Patient patient)
        {
            if (id != patient.Id)
            {
                return BadRequest();
            }

            if (await _patientRepository.EmbgExistsAsync(patient.Embg, id))
            {
                return BadRequest(new { message = "A patient with this EMBG already exists." });
            }

            var updated = await _patientRepository.UpdateAsync(patient);
            if (!updated)
            {
                return NotFound();
            }

            return NoContent();
        }

        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeletePatient(int id)
        {
            var deleted = await _patientRepository.DeleteAsync(id);
            if (!deleted)
            {
                return NotFound();
            }

            return NoContent();
        }

        private bool IsAdministrator() =>
    string.Equals(Request.Headers["X-User-Role"].ToString(), Roles.Administrator, StringComparison.OrdinalIgnoreCase);

        [HttpGet("deleted")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(IEnumerable<Patient>))]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<IEnumerable<Patient>>> GetDeletedPatients()
        {
            if (!IsAdministrator())
                return StatusCode(StatusCodes.Status403Forbidden, new { message = "Only administrators can view deleted patients." });

            return Ok(await _patientRepository.GetDeletedAsync());
        }

        [HttpPost("{id}/restore")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> RestorePatient(int id)
        {
            if (!IsAdministrator())
                return StatusCode(StatusCodes.Status403Forbidden, new { message = "Only administrators can restore patients." });

            var patient = await _patientRepository.GetDeletedByIdAsync(id);
            if (patient == null)
            {
                return NotFound();
            }

            if (await _patientRepository.EmbgExistsAsync(patient.Embg, null))
            {
                return Conflict(new { message = "An active patient with this EMBG already exists." });
            }

            var restored = await _patientRepository.RestoreAsync(id);
            if (!restored)
            {
                return NotFound();
            }

            return NoContent();
        }

        [HttpDelete("{id}/permanent")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> PermanentDeletePatient(int id)
        {
            if (!IsAdministrator())
                return StatusCode(StatusCodes.Status403Forbidden, new { message = "Only administrators can permanently delete patients." });

            var patient = await _patientRepository.GetDeletedByIdAsync(id);
            if (patient == null)
            {
                return NotFound(new { message = "Patient must be deleted before it can be permanently removed." });
            }

            var deleted = await _patientRepository.PermanentDeleteAsync(id);
            if (!deleted)
            {
                return NotFound();
            }

            return NoContent();
        }
    }
}