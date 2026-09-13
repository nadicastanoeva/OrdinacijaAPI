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

        public async Task<int> CreateAsync(Doctor doctor)
        {
            using (var conn = new FbConnection(_connectionString))
            {
                await conn.OpenAsync();

                string sql = "INSERT INTO DOCTORS (ID, FIRSTNAME, LASTNAME, SPECIALTY) VALUES (@Id, @FirstName, @LastName, @Specialty)";

                using (var cmd = new FbCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@Id", doctor.Id);
                    cmd.Parameters.AddWithValue("@FirstName", doctor.FirstName);
                    cmd.Parameters.AddWithValue("@LastName", doctor.LastName);
                    cmd.Parameters.AddWithValue("@Specialty", doctor.Specialty);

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

                using (var cmd = new FbCommand("DELETE FROM DOCTORS WHERE ID = @Id", conn))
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
                using (var cmd = new FbCommand("SELECT ID, FIRSTNAME, LASTNAME, SPECIALTY FROM DOCTORS", conn))
                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        doctors.Add(new Doctor
                        {
                            Id = reader.GetInt32(0),
                            FirstName = reader.GetString(1),
                            LastName = reader.GetString(2),
                            Specialty = reader.IsDBNull(3) ? string.Empty : reader.GetString(3)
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
                using (var cmd = new FbCommand("SELECT ID, FIRSTNAME, LASTNAME, SPECIALTY FROM DOCTORS WHERE ID = @Id", conn))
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
                                Specialty = reader.IsDBNull(3) ? string.Empty : reader.GetString(3)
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

                string sql = "UPDATE DOCTORS SET FIRSTNAME = @FirstName, LASTNAME = @LastName, SPECIALTY = @Specialty WHERE ID = @Id";

                using (var cmd = new FbCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@Id", doctor.Id);
                    cmd.Parameters.AddWithValue("@FirstName", doctor.FirstName);
                    cmd.Parameters.AddWithValue("@LastName", doctor.LastName);
                    cmd.Parameters.AddWithValue("@Specialty", doctor.Specialty);

                    int rowsAffected = await cmd.ExecuteNonQueryAsync();
                    return rowsAffected > 0;
                }
            }
        }
    }
}