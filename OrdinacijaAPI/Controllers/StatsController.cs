using System.Globalization;
using FirebirdSql.Data.FirebirdClient;
using Microsoft.AspNetCore.Mvc;
using OrdinacijaAPI.Models;

namespace OrdinacijaAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Produces("application/json")]
    public class StatsController : ControllerBase
    {
        private readonly string _connectionString;

        public StatsController(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("FirebirdConnection")!;
        }

        private bool IsAdministrator() =>
            string.Equals(Request.Headers["X-User-Role"].ToString(), Roles.Administrator, StringComparison.OrdinalIgnoreCase);

        private static async Task<int> ScalarAsync(FbConnection conn, string sql)
        {
            using var cmd = new FbCommand(sql, conn);
            var value = await cmd.ExecuteScalarAsync();
            return value == null || value == DBNull.Value ? 0 : Convert.ToInt32(value);
        }

        private static async Task<List<LabelCount>> GroupAsync(FbConnection conn, string sql)
        {
            var list = new List<LabelCount>();
            using var cmd = new FbCommand(sql, conn);
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(new LabelCount
                {
                    Label = reader.IsDBNull(0) || string.IsNullOrWhiteSpace(reader.GetString(0)) ? "Other" : reader.GetString(0),
                    Count = Convert.ToInt32(reader.GetValue(1))
                });
            }
            return list;
        }

        [HttpGet("overview")]
        public async Task<ActionResult<StatsOverview>> GetOverview()
        {
            if (!IsAdministrator())
                return StatusCode(StatusCodes.Status403Forbidden, new { message = "Only administrators can view statistics." });

            var culture = CultureInfo.InvariantCulture;
            DateTime today = DateTime.Today;

            DateTime firstMonth = new DateTime(today.Year, today.Month, 1).AddMonths(-9);
            DateTime monthsEnd = new DateTime(today.Year, today.Month, 1).AddMonths(3);

            int offset = ((int)today.DayOfWeek + 6) % 7;
            DateTime currentWeek = today.AddDays(-offset);
            DateTime firstWeek = currentWeek.AddDays(-7 * 8);
            DateTime weeksEnd = currentWeek.AddDays(7 * 4);

            DateTime from = firstMonth < firstWeek ? firstMonth : firstWeek;
            DateTime to = monthsEnd > weeksEnd ? monthsEnd : weeksEnd;

            var result = new StatsOverview();
            var perDay = new Dictionary<DateTime, int>();

            using var conn = new FbConnection(_connectionString);
            await conn.OpenAsync();

            result.Doctors = await ScalarAsync(conn, "SELECT COUNT(*) FROM DOCTORS WHERE IS_DELETED = 0");
            result.Patients = await ScalarAsync(conn, "SELECT COUNT(*) FROM PATIENTS WHERE IS_DELETED = 0");
            result.TotalAppointments = await ScalarAsync(conn, "SELECT COUNT(*) FROM APPOINTMENTS WHERE IS_DELETED = 0");
            result.UpcomingAppointments = await ScalarAsync(conn, "SELECT COUNT(*) FROM APPOINTMENTS WHERE IS_DELETED = 0 AND STATUS = 'Scheduled' AND APPOINTMENTDATE >= CURRENT_DATE");
            result.CompletedAppointments = await ScalarAsync(conn, "SELECT COUNT(*) FROM APPOINTMENTS WHERE IS_DELETED = 0 AND STATUS = 'Completed'");

            using (var cmd = new FbCommand("SELECT APPOINTMENTDATE, COUNT(*) FROM APPOINTMENTS WHERE IS_DELETED = 0 AND APPOINTMENTDATE >= @From AND APPOINTMENTDATE < @To GROUP BY APPOINTMENTDATE", conn))
            {
                cmd.Parameters.AddWithValue("@From", from);
                cmd.Parameters.AddWithValue("@To", to);
                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    perDay[reader.GetDateTime(0).Date] = Convert.ToInt32(reader.GetValue(1));
                }
            }

            for (int i = 0; i < 12; i++)
            {
                DateTime start = firstMonth.AddMonths(i);
                DateTime end = start.AddMonths(1);
                result.Monthly.Add(new LabelCount
                {
                    Label = start.ToString("MMM yyyy", culture),
                    Count = perDay.Where(p => p.Key >= start && p.Key < end).Sum(p => p.Value)
                });
            }

            for (int i = 0; i < 12; i++)
            {
                DateTime start = firstWeek.AddDays(7 * i);
                DateTime end = start.AddDays(7);
                result.Weekly.Add(new LabelCount
                {
                    Label = start.ToString("dd.MM", culture),
                    Count = perDay.Where(p => p.Key >= start && p.Key < end).Sum(p => p.Value)
                });
            }

            result.BySpecialty = await GroupAsync(conn,
                "SELECT D.SPECIALTY, COUNT(*) FROM APPOINTMENTS A JOIN DOCTORS D ON D.ID = A.DOCTORID WHERE A.IS_DELETED = 0 GROUP BY D.SPECIALTY ORDER BY 2 DESC");

            result.ByStatus = await GroupAsync(conn,
                "SELECT STATUS, COUNT(*) FROM APPOINTMENTS WHERE IS_DELETED = 0 GROUP BY STATUS ORDER BY 2 DESC");

            return Ok(result);
        }
    }
}