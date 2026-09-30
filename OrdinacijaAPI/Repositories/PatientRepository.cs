using FirebirdSql.Data.FirebirdClient;
using OrdinacijaAPI.Models;

namespace OrdinacijaAPI.Repositories
{
    public class PatientRepository : IPatientRepository
    {
        private readonly string _connectionString;

        public PatientRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("FirebirdConnection")!;
        }

        public async Task<IEnumerable<Patient>> GetAllAsync()
        {
            var patients = new List<Patient>();

            using (var conn = new FbConnection(_connectionString))
            {
                await conn.OpenAsync();

                using (var cmd = new FbCommand("SELECT ID, FIRSTNAME, LASTNAME, EMBG, PHONE, EMAIL, IS_DELETED FROM PATIENTS WHERE IS_DELETED = 0", conn))
                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        patients.Add(new Patient
                        {
                            Id = reader.GetInt32(0),
                            FirstName = reader.GetString(1),
                            LastName = reader.GetString(2),
                            Embg = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                            Phone = reader.IsDBNull(4) ? string.Empty : reader.GetString(4),
                            Email = reader.IsDBNull(5) ? string.Empty : reader.GetString(5),
                            IsDeleted = !reader.IsDBNull(6) && reader.GetInt16(6) == 1
                        });
                    }
                }
            }

            return patients;
        }

        public async Task<Patient?> GetByIdAsync(int id)
        {
            using (var conn = new FbConnection(_connectionString))
            {
                await conn.OpenAsync();

                using (var cmd = new FbCommand("SELECT ID, FIRSTNAME, LASTNAME, EMBG, PHONE, EMAIL, IS_DELETED FROM PATIENTS WHERE ID = @Id AND IS_DELETED = 0", conn))
                {
                    cmd.Parameters.AddWithValue("@Id", id);

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            return new Patient
                            {
                                Id = reader.GetInt32(0),
                                FirstName = reader.GetString(1),
                                LastName = reader.GetString(2),
                                Embg = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                                Phone = reader.IsDBNull(4) ? string.Empty : reader.GetString(4),
                                Email = reader.IsDBNull(5) ? string.Empty : reader.GetString(5),
                                IsDeleted = !reader.IsDBNull(6) && reader.GetInt16(6) == 1
                            };
                        }
                    }
                }
            }

            return null;
        }

        public async Task<int> CreateAsync(Patient patient)
        {
            using (var conn = new FbConnection(_connectionString))
            {
                await conn.OpenAsync();

                string sql = @"INSERT INTO PATIENTS (FIRSTNAME, LASTNAME, EMBG, PHONE, EMAIL, IS_DELETED) 
                      VALUES (@FirstName, @LastName, @Embg, @Phone, @Email, 0) 
                      RETURNING ID;";

                using (var cmd = new FbCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@FirstName", patient.FirstName);
                    cmd.Parameters.AddWithValue("@LastName", patient.LastName);
                    cmd.Parameters.AddWithValue("@Embg", patient.Embg);
                    cmd.Parameters.AddWithValue("@Phone", patient.Phone ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@Email", patient.Email ?? (object)DBNull.Value);

                    var newId = await cmd.ExecuteScalarAsync();
                    return Convert.ToInt32(newId);
                }
            }
        }

        public async Task<bool> UpdateAsync(Patient patient)
        {
            using (var conn = new FbConnection(_connectionString))
            {
                await conn.OpenAsync();

                string sql = "UPDATE PATIENTS SET FIRSTNAME = @FirstName, LASTNAME = @LastName, EMBG = @Embg, PHONE = @Phone, EMAIL = @Email WHERE ID = @Id AND IS_DELETED = 0";

                using (var cmd = new FbCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@Id", patient.Id);
                    cmd.Parameters.AddWithValue("@FirstName", patient.FirstName);
                    cmd.Parameters.AddWithValue("@LastName", patient.LastName);
                    cmd.Parameters.AddWithValue("@Embg", patient.Embg);
                    cmd.Parameters.AddWithValue("@Phone", patient.Phone);
                    cmd.Parameters.AddWithValue("@Email", patient.Email);

                    int rowsAffected = await cmd.ExecuteNonQueryAsync();
                    return rowsAffected > 0;
                }
            }
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using (var conn = new FbConnection(_connectionString))
            {
                await conn.OpenAsync();

                using (var cmd = new FbCommand("UPDATE PATIENTS SET IS_DELETED = 1 WHERE ID = @Id AND IS_DELETED = 0", conn))
                {
                    cmd.Parameters.AddWithValue("@Id", id);

                    int rowsAffected = await cmd.ExecuteNonQueryAsync();
                    return rowsAffected > 0;
                }
            }
        }
        public async Task<IEnumerable<Patient>> GetDeletedAsync()
        {
            var patients = new List<Patient>();

            using (var conn = new FbConnection(_connectionString))
            {
                await conn.OpenAsync();

                using (var cmd = new FbCommand("SELECT ID, FIRSTNAME, LASTNAME, EMBG, PHONE, EMAIL, IS_DELETED FROM PATIENTS WHERE IS_DELETED = 1", conn))
                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        patients.Add(new Patient
                        {
                            Id = reader.GetInt32(0),
                            FirstName = reader.GetString(1),
                            LastName = reader.GetString(2),
                            Embg = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                            Phone = reader.IsDBNull(4) ? string.Empty : reader.GetString(4),
                            Email = reader.IsDBNull(5) ? string.Empty : reader.GetString(5),
                            IsDeleted = !reader.IsDBNull(6) && reader.GetInt16(6) == 1
                        });
                    }
                }
            }

            return patients;
        }

        public async Task<Patient?> GetDeletedByIdAsync(int id)
        {
            using (var conn = new FbConnection(_connectionString))
            {
                await conn.OpenAsync();

                using (var cmd = new FbCommand("SELECT ID, FIRSTNAME, LASTNAME, EMBG, PHONE, EMAIL, IS_DELETED FROM PATIENTS WHERE ID = @Id AND IS_DELETED = 1", conn))
                {
                    cmd.Parameters.AddWithValue("@Id", id);

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            return new Patient
                            {
                                Id = reader.GetInt32(0),
                                FirstName = reader.GetString(1),
                                LastName = reader.GetString(2),
                                Embg = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                                Phone = reader.IsDBNull(4) ? string.Empty : reader.GetString(4),
                                Email = reader.IsDBNull(5) ? string.Empty : reader.GetString(5),
                                IsDeleted = !reader.IsDBNull(6) && reader.GetInt16(6) == 1
                            };
                        }
                    }
                }
            }

            return null;
        }

        public async Task<bool> RestoreAsync(int id)
        {
            using (var conn = new FbConnection(_connectionString))
            {
                await conn.OpenAsync();

                using (var cmd = new FbCommand("UPDATE PATIENTS SET IS_DELETED = 0 WHERE ID = @Id AND IS_DELETED = 1", conn))
                {
                    cmd.Parameters.AddWithValue("@Id", id);

                    int rowsAffected = await cmd.ExecuteNonQueryAsync();
                    return rowsAffected > 0;
                }
            }
        }

        public async Task<bool> PermanentDeleteAsync(int id)
        {
            using (var conn = new FbConnection(_connectionString))
            {
                await conn.OpenAsync();

                using (var transaction = conn.BeginTransaction())
                {
                    try
                    {
                        string[] childStatements =
                        {
                    "DELETE FROM NOTIFICATIONS WHERE PATIENT_ID = @Id",
                    "DELETE FROM NOTIFICATIONS WHERE RELATED_APPOINTMENT_ID IN (SELECT ID FROM APPOINTMENTS WHERE PATIENTID = @Id)",
                    "DELETE FROM NOTIFICATIONS WHERE USER_ID IN (SELECT ID FROM USERS WHERE PATIENT_ID = @Id)",
                    "DELETE FROM MEDICAL_RECORDS WHERE PATIENT_ID = @Id",
                    "DELETE FROM MEDICAL_RECORDS WHERE APPOINTMENT_ID IN (SELECT ID FROM APPOINTMENTS WHERE PATIENTID = @Id)",
                    "DELETE FROM APPOINTMENTS WHERE PATIENTID = @Id",
                    "DELETE FROM USERS WHERE PATIENT_ID = @Id"
                };

                        foreach (var sql in childStatements)
                        {
                            using (var child = new FbCommand(sql, conn, transaction))
                            {
                                child.Parameters.AddWithValue("@Id", id);
                                await child.ExecuteNonQueryAsync();
                            }
                        }

                        int rowsAffected;
                        using (var cmd = new FbCommand("DELETE FROM PATIENTS WHERE ID = @Id AND IS_DELETED = 1", conn, transaction))
                        {
                            cmd.Parameters.AddWithValue("@Id", id);
                            rowsAffected = await cmd.ExecuteNonQueryAsync();
                        }

                        if (rowsAffected == 0)
                        {
                            transaction.Rollback();
                            return false;
                        }

                        transaction.Commit();
                        return true;
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        public async Task<bool> EmbgExistsAsync(string embg, int? excludeId)
        {
            using (var conn = new FbConnection(_connectionString))
            {
                await conn.OpenAsync();

                string sql = excludeId.HasValue
                    ? "SELECT COUNT(*) FROM PATIENTS WHERE EMBG = @Embg AND ID <> @ExcludeId AND IS_DELETED = 0"
                    : "SELECT COUNT(*) FROM PATIENTS WHERE EMBG = @Embg AND IS_DELETED = 0";

                using (var cmd = new FbCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@Embg", embg);
                    if (excludeId.HasValue)
                    {
                        cmd.Parameters.AddWithValue("@ExcludeId", excludeId.Value);
                    }

                    var count = Convert.ToInt32(await cmd.ExecuteScalarAsync());
                    return count > 0;
                }
            }
        }
        public async Task<PagedResult<Patient>> GetPagedAsync(string? search, string? sort, bool desc, int page, int pageSize)
        {
            page = Math.Max(page, 1);
            pageSize = Math.Clamp(pageSize, 1, 100);
            string dir = desc ? "DESC" : "ASC";
            string orderBy = sort?.ToLowerInvariant() switch
            {
                "embg" => $"EMBG {dir}",
                "phone" => $"PHONE {dir}, LASTNAME ASC",
                "email" => $"EMAIL {dir}, LASTNAME ASC",
                _ => $"LASTNAME {dir}, FIRSTNAME {dir}"
            };

            bool hasSearch = !string.IsNullOrWhiteSpace(search);
            string pattern = "%" + search?.Trim().ToUpperInvariant() + "%";
            string where = "IS_DELETED = 0";
            if (hasSearch)
                where += " AND (UPPER(FIRSTNAME || ' ' || LASTNAME) LIKE @Search OR UPPER(LASTNAME || ' ' || FIRSTNAME) LIKE @Search OR EMBG LIKE @Search OR PHONE LIKE @Search OR UPPER(EMAIL) LIKE @Search)";

            var result = new PagedResult<Patient> { PageNumber = page, PageSize = pageSize };

            using var conn = new FbConnection(_connectionString);
            await conn.OpenAsync();

            using (var countCmd = new FbCommand($"SELECT COUNT(*) FROM PATIENTS WHERE {where}", conn))
            {
                if (hasSearch) countCmd.Parameters.AddWithValue("@Search", pattern);
                result.TotalCount = Convert.ToInt32(await countCmd.ExecuteScalarAsync());
            }

            string sql = $"SELECT ID, FIRSTNAME, LASTNAME, EMBG, PHONE, EMAIL, IS_DELETED FROM PATIENTS WHERE {where} ORDER BY {orderBy} OFFSET {(page - 1) * pageSize} ROWS FETCH NEXT {pageSize} ROWS ONLY";
            using var cmd = new FbCommand(sql, conn);
            if (hasSearch) cmd.Parameters.AddWithValue("@Search", pattern);
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                result.Items.Add(new Patient
                {
                    Id = reader.GetInt32(0),
                    FirstName = reader.GetString(1),
                    LastName = reader.GetString(2),
                    Embg = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                    Phone = reader.IsDBNull(4) ? string.Empty : reader.GetString(4),
                    Email = reader.IsDBNull(5) ? string.Empty : reader.GetString(5),
                    IsDeleted = !reader.IsDBNull(6) && reader.GetInt16(6) == 1
                });
            }

            return result;
        }
    }
}