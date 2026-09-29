using FirebirdSql.Data.FirebirdClient;
using OrdinacijaAPI.Models;

namespace OrdinacijaAPI.Repositories
{
    public class DoctorRepository : IDoctorRepository
    {
        private readonly string _connectionString;

        public DoctorRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("FirebirdConnection")!;
        }

        private static TimeSpan GetTimeSpanValue(object dbValue, TimeSpan defaultValue)
        {
            if (dbValue == null || dbValue == DBNull.Value)
            {
                return defaultValue;
            }

            if (dbValue is TimeSpan ts)
            {
                return ts;
            }

            if (dbValue is DateTime dt)
            {
                return dt.TimeOfDay;
            }

            return TimeSpan.TryParse(dbValue.ToString(), out var parsed) ? parsed : defaultValue;
        }

        public async Task<int> CreateAsync(Doctor doctor)
        {
            using (var conn = new FbConnection(_connectionString))
            {
                await conn.OpenAsync();

                string sql = "INSERT INTO DOCTORS (ID, FIRSTNAME, LASTNAME, SPECIALTY, WORKSTARTTIME, WORKENDTIME, WORKDAYS, IS_DELETED) VALUES (@Id, @FirstName, @LastName, @Specialty, @WorkStartTime, @WorkEndTime, @WorkDays, 0)";

                using (var cmd = new FbCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@Id", doctor.Id);
                    cmd.Parameters.AddWithValue("@FirstName", doctor.FirstName);
                    cmd.Parameters.AddWithValue("@LastName", doctor.LastName);
                    cmd.Parameters.AddWithValue("@Specialty", doctor.Specialty);
                    cmd.Parameters.AddWithValue("@WorkStartTime", doctor.WorkStartTime);
                    cmd.Parameters.AddWithValue("@WorkEndTime", doctor.WorkEndTime);
                    cmd.Parameters.AddWithValue("@WorkDays", doctor.WorkDays ?? "1,2,3,4,5");

                    await cmd.ExecuteNonQueryAsync();
                    return doctor.Id;
                }
            }
        }

        public async Task<bool> DeleteAsync(Doctor doctor)
        {
            using (var conn = new FbConnection(_connectionString))
            {
                await conn.OpenAsync();

                using (var cmd = new FbCommand("UPDATE DOCTORS SET IS_DELETED = 1 WHERE ID = @Id AND IS_DELETED = 0", conn))
                {
                    cmd.Parameters.AddWithValue("@Id", doctor.Id);

                    int rowsAffected = await cmd.ExecuteNonQueryAsync();
                    return rowsAffected > 0;
                }
            }
        }

        public async Task<IEnumerable<Doctor>> GetAllAsync()
        {
            var doctors = new List<Doctor>();
            using (var conn = new FbConnection(_connectionString))
            {
                await conn.OpenAsync();
                using (var cmd = new FbCommand("SELECT ID, FIRSTNAME, LASTNAME, SPECIALTY, WORKSTARTTIME, WORKENDTIME, WORKDAYS, IS_DELETED FROM DOCTORS WHERE IS_DELETED = 0", conn))
                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        doctors.Add(new Doctor
                        {
                            Id = reader.GetInt32(0),
                            FirstName = reader.GetString(1),
                            LastName = reader.GetString(2),
                            Specialty = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                            WorkStartTime = reader.IsDBNull(4) ? new TimeSpan(8, 0, 0) : GetTimeSpanValue(reader.GetValue(4), new TimeSpan(8, 0, 0)),
                            WorkEndTime = reader.IsDBNull(5) ? new TimeSpan(16, 0, 0) : GetTimeSpanValue(reader.GetValue(5), new TimeSpan(16, 0, 0)),
                            WorkDays = reader.IsDBNull(6) ? "1,2,3,4,5" : reader.GetString(6),
                            IsDeleted = !reader.IsDBNull(7) && reader.GetInt16(7) == 1
                        });
                    }
                }
            }
            return doctors;
        }

        public async Task<Doctor?> GetByIdAsync(int id)
        {
            using (var conn = new FbConnection(_connectionString))
            {
                await conn.OpenAsync();
                using (var cmd = new FbCommand("SELECT ID, FIRSTNAME, LASTNAME, SPECIALTY, WORKSTARTTIME, WORKENDTIME, WORKDAYS, IS_DELETED FROM DOCTORS WHERE ID = @Id AND IS_DELETED = 0", conn))
                {
                    cmd.Parameters.AddWithValue("@Id", id);

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            return new Doctor
                            {
                                Id = reader.GetInt32(0),
                                FirstName = reader.GetString(1),
                                LastName = reader.GetString(2),
                                Specialty = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                                WorkStartTime = reader.IsDBNull(4) ? new TimeSpan(8, 0, 0) : GetTimeSpanValue(reader.GetValue(4), new TimeSpan(8, 0, 0)),
                                WorkEndTime = reader.IsDBNull(5) ? new TimeSpan(16, 0, 0) : GetTimeSpanValue(reader.GetValue(5), new TimeSpan(16, 0, 0)),
                                WorkDays = reader.IsDBNull(6) ? "1,2,3,4,5" : reader.GetString(6),
                                IsDeleted = !reader.IsDBNull(7) && reader.GetInt16(7) == 1
                            };
                        }
                    }
                }
            }
            return null;
        }

        public async Task<bool> UpdateAsync(Doctor doctor)
        {
            using (var conn = new FbConnection(_connectionString))
            {
                await conn.OpenAsync();

                string sql = "UPDATE DOCTORS SET FIRSTNAME = @FirstName, LASTNAME = @LastName, SPECIALTY = @Specialty, WORKSTARTTIME = @WorkStartTime, WORKENDTIME = @WorkEndTime, WORKDAYS = @WorkDays WHERE ID = @Id AND IS_DELETED = 0";

                using (var cmd = new FbCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@Id", doctor.Id);
                    cmd.Parameters.AddWithValue("@FirstName", doctor.FirstName);
                    cmd.Parameters.AddWithValue("@LastName", doctor.LastName);
                    cmd.Parameters.AddWithValue("@Specialty", doctor.Specialty);
                    cmd.Parameters.AddWithValue("@WorkStartTime", doctor.WorkStartTime);
                    cmd.Parameters.AddWithValue("@WorkEndTime", doctor.WorkEndTime);
                    cmd.Parameters.AddWithValue("@WorkDays", doctor.WorkDays ?? "1,2,3,4,5");

                    int rowsAffected = await cmd.ExecuteNonQueryAsync();
                    return rowsAffected > 0;
                }
            }
        }
    }
}