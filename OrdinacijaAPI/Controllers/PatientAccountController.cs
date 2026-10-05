using FirebirdSql.Data.FirebirdClient;
using Microsoft.AspNetCore.Mvc;

namespace OrdinacijaAPI.Controllers
{
    [ApiController]
    [Route("api/patients/{patientId:int}/account")]
    public class PatientAccountController : ControllerBase
    {
        private readonly string _connectionString;

        public PatientAccountController(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("FirebirdConnection")!;
        }

        [HttpGet]
        public async Task<IActionResult> Get(int patientId)
        {
            using var connection = new FbConnection(_connectionString);
            await connection.OpenAsync();

            using var command = new FbCommand(
                "SELECT FIRST 1 USERNAME FROM USERS WHERE PATIENT_ID = @PatientId", connection);
            command.Parameters.AddWithValue("@PatientId", patientId);

            var result = await command.ExecuteScalarAsync();
            if (result == null || result == DBNull.Value)
                return Ok(new { hasAccount = false, username = (string?)null });

            return Ok(new { hasAccount = true, username = result.ToString() });
        }
    }
}