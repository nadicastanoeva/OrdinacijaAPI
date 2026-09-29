using Microsoft.AspNetCore.Mvc;
using OrdinacijaAPI.Models;
using OrdinacijaAPI.Repositories;

namespace OrdinacijaAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Produces("application/json")]
    public class AuditLogController : ControllerBase
    {
        private readonly IAuditLogRepository _repo;

        public AuditLogController(IAuditLogRepository repo) => _repo = repo;

        [HttpGet]
        public async Task<ActionResult<AuditLogPage>> Get([FromQuery] AuditLogQuery query)
        {
            if (!string.Equals(Request.Headers["X-User-Role"].ToString(), "Administrator", StringComparison.OrdinalIgnoreCase))
                return StatusCode(StatusCodes.Status403Forbidden, new { message = "Only administrators can view the audit log." });

            return Ok(await _repo.QueryAsync(query));
        }
    }
}