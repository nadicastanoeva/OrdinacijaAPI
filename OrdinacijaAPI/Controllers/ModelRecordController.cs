using Microsoft.AspNetCore.Mvc;
using OrdinacijaAPI.Models;
using OrdinacijaAPI.Repositories;

namespace OrdinacijaAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MedicalRecordController : ControllerBase
    {
        private readonly IMedicalRecordRepository _repository;
        private readonly IAppointmentRepository _appointmentRepository;

        public MedicalRecordController(
            IMedicalRecordRepository repository,
            IAppointmentRepository appointmentRepository)
        {
            _repository = repository;
            _appointmentRepository = appointmentRepository;
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var record = await _repository.GetByIdAsync(id);
            if (record == null) return NotFound();
            return Ok(record);
        }

        [HttpGet("appointment/{appointmentId:int}")]
        public async Task<IActionResult> GetByAppointmentId(int appointmentId)
        {
            var record = await _repository.GetByAppointmentIdAsync(appointmentId);
            if (record == null) return NotFound();
            return Ok(record);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] MedicalRecord model)
        {
            if (model == null) return BadRequest("Invalid model");

            var success = await _repository.AddAsync(model);
            if (!success) return StatusCode(500, "Could not save record");

            return Ok(new { success = true });
        }
    }
}