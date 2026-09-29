using Microsoft.AspNetCore.Mvc;
using OrdinacijaAPI.Models;
using OrdinacijaAPI.Repositories;

namespace OrdinacijaAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DoctorWorkingHoursController : ControllerBase
    {
        private readonly IDoctorWorkingHoursRepository _repository;

        public DoctorWorkingHoursController(IDoctorWorkingHoursRepository repository)
        {
            _repository = repository;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<DoctorWorkingHours>>> GetRange(
            [FromQuery] int doctorId,
            [FromQuery] DateTime fromDate,
            [FromQuery] DateTime toDate)
        {
            var result = await _repository.GetByDoctorAndRangeAsync(doctorId, fromDate, toDate);
            return Ok(result);
        }

        [HttpPost]
        public async Task<IActionResult> Upsert([FromBody] DoctorWorkingHours entry)
        {
            bool success = await _repository.UpsertAsync(entry);
            if (!success)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Failed to save working hours." });
            }

            return Ok(new { success = true });
        }

        [HttpDelete]
        public async Task<IActionResult> Delete([FromQuery] int doctorId, [FromQuery] DateTime date)
        {
            bool success = await _repository.DeleteAsync(doctorId, date);
            return Ok(new { success });
        }

        private bool IsAdministrator() =>
    string.Equals(Request.Headers["X-User-Role"].ToString(), Roles.Administrator, StringComparison.OrdinalIgnoreCase);

        [HttpGet("deleted")]
        public async Task<ActionResult<IEnumerable<DoctorWorkingHours>>> GetDeleted([FromQuery] int doctorId)
        {
            if (!IsAdministrator())
                return StatusCode(StatusCodes.Status403Forbidden, new { message = "Only administrators can view deleted working hours." });

            return Ok(await _repository.GetDeletedAsync(doctorId));
        }

        [HttpPost("{id}/restore")]
        public async Task<IActionResult> Restore(int id)
        {
            if (!IsAdministrator())
                return StatusCode(StatusCodes.Status403Forbidden, new { message = "Only administrators can restore working hours." });

            var restored = await _repository.RestoreAsync(id);
            if (!restored) return NotFound(new { message = "Deleted entry not found." });
            return NoContent();
        }

        [HttpDelete("{id}/permanent")]
        public async Task<IActionResult> PermanentDelete(int id)
        {
            if (!IsAdministrator())
                return StatusCode(StatusCodes.Status403Forbidden, new { message = "Only administrators can permanently delete working hours." });

            var deleted = await _repository.PermanentDeleteAsync(id);
            if (!deleted) return NotFound(new { message = "Entry must be deleted before it can be permanently removed." });
            return NoContent();
        }

    }
}