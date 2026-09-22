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

    }
}