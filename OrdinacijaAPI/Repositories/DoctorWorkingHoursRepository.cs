using FirebirdSql.Data.FirebirdClient;
using OrdinacijaAPI.Models;

namespace OrdinacijaAPI.Repositories
{
    public class DoctorWorkingHoursRepository : IDoctorWorkingHoursRepository
    {
        private readonly string _connectionString;

        public DoctorWorkingHoursRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("FirebirdConnection")!;
        }

        private static TimeSpan? GetNullableTimeSpan(object dbValue)
        {
            if (dbValue == null || dbValue == DBNull.Value) return null;
            if (dbValue is TimeSpan ts) return ts;
            if (dbValue is DateTime dt) return dt.TimeOfDay;
            return TimeSpan.TryParse(dbValue.ToString(), out var parsed) ? parsed : null;
        }

        public async Task<IEnumerable<DoctorWorkingHours>> GetByDoctorAndRangeAsync(int doctorId, DateTime fromDate, DateTime toDate)
        {
            var result = new List<DoctorWorkingHours>();

            using (var conn = new FbConnection(_connectionString))
            {
                await conn.OpenAsync();

                string sql = @"
                    SELECT ID, DOCTORID, WORKDATE, STARTTIME, ENDTIME, ISDAYOFF
                    FROM DOCTORWORKINGHOURS
                    WHERE DOCTORID = @DoctorId
                      AND WORKDATE BETWEEN @FromDate AND @ToDate
                      AND IS_DELETED = 0
                    ORDER BY WORKDATE";

                using (var cmd = new FbCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@DoctorId", doctorId);
                    cmd.Parameters.AddWithValue("@FromDate", fromDate.Date);
                    cmd.Parameters.AddWithValue("@ToDate", toDate.Date);

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            result.Add(new DoctorWorkingHours
                            {
                                Id = reader.GetInt32(0),
                                DoctorId = reader.GetInt32(1),
                                WorkDate = reader.GetDateTime(2),
                                StartTime = reader.IsDBNull(3) ? null : GetNullableTimeSpan(reader.GetValue(3)),
                                EndTime = reader.IsDBNull(4) ? null : GetNullableTimeSpan(reader.GetValue(4)),
                                IsDayOff = !reader.IsDBNull(5) && reader.GetInt16(5) == 1
                            });
                        }
                    }
                }
            }

            return result;
        }

        public async Task<DoctorWorkingHours?> GetByDoctorAndDateAsync(int doctorId, DateTime date)
        {
            using (var conn = new FbConnection(_connectionString))
            {
                await conn.OpenAsync();

                string sql = @"
                    SELECT ID, DOCTORID, WORKDATE, STARTTIME, ENDTIME, ISDAYOFF
                    FROM DOCTORWORKINGHOURS
                    WHERE DOCTORID = @DoctorId AND WORKDATE = @WorkDate AND IS_DELETED = 0";

                using (var cmd = new FbCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@DoctorId", doctorId);
                    cmd.Parameters.AddWithValue("@WorkDate", date.Date);

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            return new DoctorWorkingHours
                            {
                                Id = reader.GetInt32(0),
                                DoctorId = reader.GetInt32(1),
                                WorkDate = reader.GetDateTime(2),
                                StartTime = reader.IsDBNull(3) ? null : GetNullableTimeSpan(reader.GetValue(3)),
                                EndTime = reader.IsDBNull(4) ? null : GetNullableTimeSpan(reader.GetValue(4)),
                                IsDayOff = !reader.IsDBNull(5) && reader.GetInt16(5) == 1
                            };
                        }
                    }
                }
            }

            return null;
        }

        public async Task<bool> UpsertAsync(DoctorWorkingHours entry)
        {
            using (var conn = new FbConnection(_connectionString))
            {
                await conn.OpenAsync();

                string updateSql = @"
            UPDATE DOCTORWORKINGHOURS
            SET STARTTIME = @StartTime, ENDTIME = @EndTime, ISDAYOFF = @IsDayOff, IS_DELETED = 0
            WHERE DOCTORID = @DoctorId AND WORKDATE = @WorkDate";

                using (var cmd = new FbCommand(updateSql, conn))
                {
                    cmd.Parameters.AddWithValue("@DoctorId", entry.DoctorId);
                    cmd.Parameters.AddWithValue("@WorkDate", entry.WorkDate.Date);
                    cmd.Parameters.AddWithValue("@StartTime", (object?)entry.StartTime ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@EndTime", (object?)entry.EndTime ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@IsDayOff", entry.IsDayOff ? 1 : 0);

                    int rows = await cmd.ExecuteNonQueryAsync();
                    if (rows > 0)
                    {
                        return true;
                    }
                }

                string insertSql = @"
            INSERT INTO DOCTORWORKINGHOURS (ID, DOCTORID, WORKDATE, STARTTIME, ENDTIME, ISDAYOFF, IS_DELETED)
            VALUES (NEXT VALUE FOR SEQ_DOCTORWORKINGHOURS_ID, @DoctorId, @WorkDate, @StartTime, @EndTime, @IsDayOff, 0)";

                using (var cmd = new FbCommand(insertSql, conn))
                {
                    cmd.Parameters.AddWithValue("@DoctorId", entry.DoctorId);
                    cmd.Parameters.AddWithValue("@WorkDate", entry.WorkDate.Date);
                    cmd.Parameters.AddWithValue("@StartTime", (object?)entry.StartTime ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@EndTime", (object?)entry.EndTime ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@IsDayOff", entry.IsDayOff ? 1 : 0);

                    int rows = await cmd.ExecuteNonQueryAsync();
                    return rows > 0;
                }
            }
        }

        public async Task<bool> DeleteAsync(int doctorId, DateTime date)
        {
            using (var conn = new FbConnection(_connectionString))
            {
                await conn.OpenAsync();

                using (var cmd = new FbCommand("UPDATE DOCTORWORKINGHOURS SET IS_DELETED = 1 WHERE DOCTORID = @DoctorId AND WORKDATE = @WorkDate AND IS_DELETED = 0", conn))
                {
                    cmd.Parameters.AddWithValue("@DoctorId", doctorId);
                    cmd.Parameters.AddWithValue("@WorkDate", date.Date);

                    int rows = await cmd.ExecuteNonQueryAsync();
                    return rows > 0;
                }
            }
        }

        public async Task<IEnumerable<DoctorWorkingHours>> GetDeletedAsync(int doctorId)
        {
            var result = new List<DoctorWorkingHours>();

            using (var conn = new FbConnection(_connectionString))
            {
                await conn.OpenAsync();

                string sql = @"
            SELECT ID, DOCTORID, WORKDATE, STARTTIME, ENDTIME, ISDAYOFF
            FROM DOCTORWORKINGHOURS
            WHERE DOCTORID = @DoctorId AND IS_DELETED = 1
            ORDER BY WORKDATE DESC";

                using (var cmd = new FbCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@DoctorId", doctorId);

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            result.Add(new DoctorWorkingHours
                            {
                                Id = reader.GetInt32(0),
                                DoctorId = reader.GetInt32(1),
                                WorkDate = reader.GetDateTime(2),
                                StartTime = reader.IsDBNull(3) ? null : GetNullableTimeSpan(reader.GetValue(3)),
                                EndTime = reader.IsDBNull(4) ? null : GetNullableTimeSpan(reader.GetValue(4)),
                                IsDayOff = !reader.IsDBNull(5) && reader.GetInt16(5) == 1
                            });
                        }
                    }
                }
            }

            return result;
        }

        public async Task<bool> RestoreAsync(int id)
        {
            using (var conn = new FbConnection(_connectionString))
            {
                await conn.OpenAsync();

                using (var cmd = new FbCommand("UPDATE DOCTORWORKINGHOURS SET IS_DELETED = 0 WHERE ID = @Id AND IS_DELETED = 1", conn))
                {
                    cmd.Parameters.AddWithValue("@Id", id);
                    int rows = await cmd.ExecuteNonQueryAsync();
                    return rows > 0;
                }
            }
        }

        public async Task<bool> PermanentDeleteAsync(int id)
        {
            using (var conn = new FbConnection(_connectionString))
            {
                await conn.OpenAsync();

                using (var cmd = new FbCommand("DELETE FROM DOCTORWORKINGHOURS WHERE ID = @Id AND IS_DELETED = 1", conn))
                {
                    cmd.Parameters.AddWithValue("@Id", id);
                    int rows = await cmd.ExecuteNonQueryAsync();
                    return rows > 0;
                }
            }
        }

    }
}