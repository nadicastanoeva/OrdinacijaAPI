using System.Globalization;
using FirebirdSql.Data.FirebirdClient;
using Microsoft.AspNetCore.Mvc;
using OrdinacijaAPI.Models;

namespace OrdinacijaAPI.Controllers
{
    [Route("api/publicstats")]
    [ApiController]
    [Produces("application/json")]
    public class PublicStatsController : ControllerBase
    {
        private readonly string _connectionString;

        public PublicStatsController(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("FirebirdConnection")!;
        }

        private static async Task<int> ScalarAsync(FbConnection conn, string sql, params (string Name, object Value)[] args)
        {
            using var cmd = new FbCommand(sql, conn);
            foreach (var arg in args)
            {
                cmd.Parameters.AddWithValue(arg.Name, arg.Value);
            }
            var value = await cmd.ExecuteScalarAsync();
            return value == null || value == DBNull.Value ? 0 : Convert.ToInt32(value);
        }

        private static TimeSpan ToTime(FirebirdSql.Data.FirebirdClient.FbDataReader reader, int index, TimeSpan fallback)
        {
            if (reader.IsDBNull(index)) return fallback;
            object value = reader.GetValue(index);
            if (value is TimeSpan ts) return ts;
            if (value is DateTime dt) return dt.TimeOfDay;
            return TimeSpan.TryParse(value.ToString(), out var parsed) ? parsed : fallback;
        }

        [HttpGet]
        public async Task<ActionResult<PublicStats>> Get()
        {
            var culture = CultureInfo.InvariantCulture;
            DateTime today = DateTime.Today;
            DateTime monthStart = new DateTime(today.Year, today.Month, 1);
            DateTime nextMonth = monthStart.AddMonths(1);
            DateTime firstMonth = monthStart.AddMonths(-11);
            DateTime last30 = today.AddDays(-29);

            var result = new PublicStats();

            using var conn = new FbConnection(_connectionString);
            await conn.OpenAsync();

            result.TotalDoctors = await ScalarAsync(conn, "SELECT COUNT(*) FROM DOCTORS WHERE IS_DELETED = 0");
            result.TotalPatients = await ScalarAsync(conn, "SELECT COUNT(*) FROM PATIENTS WHERE IS_DELETED = 0");
            result.CompletedAppointments = await ScalarAsync(conn, "SELECT COUNT(*) FROM APPOINTMENTS WHERE IS_DELETED = 0 AND STATUS = 'Completed'");
            result.AppointmentsThisMonth = await ScalarAsync(conn,
                "SELECT COUNT(*) FROM APPOINTMENTS WHERE IS_DELETED = 0 AND STATUS <> 'Canceled' AND APPOINTMENTDATE >= @From AND APPOINTMENTDATE < @To",
                ("@From", monthStart), ("@To", nextMonth));

            int last30Count = await ScalarAsync(conn,
                "SELECT COUNT(*) FROM APPOINTMENTS WHERE IS_DELETED = 0 AND STATUS <> 'Canceled' AND APPOINTMENTDATE >= @From AND APPOINTMENTDATE <= @To",
                ("@From", last30), ("@To", today));
            result.AveragePerDay = Math.Round(last30Count / 30.0, 1);

            var perDay = new Dictionary<DateTime, int>();
            using (var cmd = new FbCommand("SELECT APPOINTMENTDATE, COUNT(*) FROM APPOINTMENTS WHERE IS_DELETED = 0 AND STATUS <> 'Canceled' AND APPOINTMENTDATE >= @From AND APPOINTMENTDATE < @To GROUP BY APPOINTMENTDATE", conn))
            {
                cmd.Parameters.AddWithValue("@From", firstMonth);
                cmd.Parameters.AddWithValue("@To", nextMonth);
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
                    Label = start.ToString("MMM yy", culture),
                    Count = perDay.Where(p => p.Key >= start && p.Key < end).Sum(p => p.Value)
                });
            }

            using (var cmd = new FbCommand("SELECT D.SPECIALTY, COUNT(*) FROM APPOINTMENTS A JOIN DOCTORS D ON D.ID = A.DOCTORID WHERE A.IS_DELETED = 0 AND A.STATUS <> 'Canceled' GROUP BY D.SPECIALTY ORDER BY 2 DESC FETCH FIRST 5 ROWS ONLY", conn))
            using (var reader = await cmd.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    string label = reader.IsDBNull(0) ? string.Empty : reader.GetString(0);
                    result.TopSpecialties.Add(new LabelCount
                    {
                        Label = string.IsNullOrWhiteSpace(label) ? "Other" : label.Trim(),
                        Count = Convert.ToInt32(reader.GetValue(1))
                    });
                }
            }

            using (var cmd = new FbCommand("SELECT FIRSTNAME, LASTNAME, SPECIALTY, WORKSTARTTIME, WORKENDTIME, WORKDAYS FROM DOCTORS WHERE IS_DELETED = 0 ORDER BY LASTNAME, FIRSTNAME", conn))
            using (var reader = await cmd.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    string first = reader.IsDBNull(0) ? string.Empty : reader.GetString(0).Trim();
                    string last = reader.IsDBNull(1) ? string.Empty : reader.GetString(1).Trim();
                    TimeSpan start = ToTime(reader, 3, new TimeSpan(8, 0, 0));
                    TimeSpan end = ToTime(reader, 4, new TimeSpan(16, 0, 0));
                    result.Doctors.Add(new PublicDoctor
                    {
                        Name = $"{first} {last}".Trim(),
                        Specialty = reader.IsDBNull(2) ? string.Empty : reader.GetString(2).Trim(),
                        WorkStart = start.ToString(@"hh\:mm"),
                        WorkEnd = end.ToString(@"hh\:mm"),
                        WorkDays = reader.IsDBNull(5) ? "1,2,3,4,5" : reader.GetString(5).Trim()
                    });
                }
            }

            return Ok(result);
        }
    }
}