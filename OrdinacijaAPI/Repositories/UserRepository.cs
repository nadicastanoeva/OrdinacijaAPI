using FirebirdSql.Data.FirebirdClient;
using Microsoft.Extensions.Configuration;
using OrdinacijaAPI.Models;

namespace OrdinacijaAPI.Repositories
{
    public interface IUserRepository
    {
        Task<User?> AuthenticateAsync(string username, string password);
        Task<string> GenerateUsernameAsync(string firstName, string lastName);
        Task<int> CreateUserAsync(User user);
        Task<bool> UsernameExistsAsync(string username);
        Task<bool> PatientHasAccountAsync(int patientId);
        Task<List<int>> GetAdminUserIdsAsync();
        Task<User?> GetByIdAsync(int id);
    }

    public class UserRepository : IUserRepository
    {
        private readonly string _connectionString;

        public UserRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("FirebirdConnection")!;
        }

        public async Task<User?> AuthenticateAsync(string username, string password)
        {
            using var connection = new FbConnection(_connectionString);
            await connection.OpenAsync();

            var query = "SELECT ID, USERNAME, PASSWORD, ROLE, PATIENT_ID, DOCTOR_ID FROM USERS WHERE USERNAME = @Username AND PASSWORD = @Password";
            using var command = new FbCommand(query, connection);
            command.Parameters.AddWithValue("@Username", username);
            command.Parameters.AddWithValue("@Password", password);

            using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return new User
                {
                    Id = Convert.ToInt32(reader["ID"]),
                    Username = reader["USERNAME"].ToString()!,
                    Password = reader["PASSWORD"].ToString()!,
                    Role = reader["ROLE"].ToString()!,
                    PatientId = reader["PATIENT_ID"] == DBNull.Value ? null : Convert.ToInt32(reader["PATIENT_ID"]),
                    DoctorId = reader["DOCTOR_ID"] == DBNull.Value ? null : Convert.ToInt32(reader["DOCTOR_ID"])
                };
            }
            return null;
        }

        public async Task<bool> UsernameExistsAsync(string username)
        {
            using var connection = new FbConnection(_connectionString);
            await connection.OpenAsync();

            var query = "SELECT COUNT(*) FROM USERS WHERE USERNAME = @Username";
            using var command = new FbCommand(query, connection);
            command.Parameters.AddWithValue("@Username", username);

            var count = Convert.ToInt32(await command.ExecuteScalarAsync());
            return count > 0;
        }

        public async Task<bool> PatientHasAccountAsync(int patientId)
        {
            using var connection = new FbConnection(_connectionString);
            await connection.OpenAsync();

            var query = "SELECT COUNT(*) FROM USERS WHERE PATIENT_ID = @PatientId";
            using var command = new FbCommand(query, connection);
            command.Parameters.AddWithValue("@PatientId", patientId);

            var count = Convert.ToInt32(await command.ExecuteScalarAsync());
            return count > 0;
        }

        public async Task<string> GenerateUsernameAsync(string firstName, string lastName)
        {
            string baseName = Normalize(firstName) + "." + Normalize(lastName);

            using var connection = new FbConnection(_connectionString);
            await connection.OpenAsync();

            var query = "SELECT USERNAME FROM USERS WHERE USERNAME STARTING WITH @BaseName";
            using var command = new FbCommand(query, connection);
            command.Parameters.AddWithValue("@BaseName", baseName + ".");

            int maxSuffix = 0;
            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var existing = reader["USERNAME"].ToString()!;
                var lastDot = existing.LastIndexOf('.');
                if (lastDot >= 0 && int.TryParse(existing.Substring(lastDot + 1), out int suffix))
                {
                    if (suffix > maxSuffix) maxSuffix = suffix;
                }
            }

            return $"{baseName}.{maxSuffix + 1}";
        }

        public async Task<int> CreateUserAsync(User user)
        {
            using var connection = new FbConnection(_connectionString);
            await connection.OpenAsync();

            var query = @"INSERT INTO USERS (USERNAME, PASSWORD, ROLE, PATIENT_ID, DOCTOR_ID)
                          VALUES (@Username, @Password, @Role, @PatientId, @DoctorId)
                          RETURNING ID";

            using var command = new FbCommand(query, connection);
            command.Parameters.AddWithValue("@Username", user.Username);
            command.Parameters.AddWithValue("@Password", user.Password);
            command.Parameters.AddWithValue("@Role", user.Role);
            command.Parameters.AddWithValue("@PatientId", user.PatientId.HasValue ? (object)user.PatientId.Value : DBNull.Value);
            command.Parameters.AddWithValue("@DoctorId", user.DoctorId.HasValue ? (object)user.DoctorId.Value : DBNull.Value);

            var result = await command.ExecuteScalarAsync();
            return Convert.ToInt32(result);
        }

        private static string Normalize(string value)
        {
            return value.Trim().ToLowerInvariant().Replace(" ", "");
        }

        public async Task<List<int>> GetAdminUserIdsAsync()
        {
            var ids = new List<int>();
            using var connection = new FbConnection(_connectionString);
            await connection.OpenAsync();

            var query = "SELECT ID FROM USERS WHERE ROLE = 'Administrator'";
            using var command = new FbCommand(query, connection);
            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                ids.Add(Convert.ToInt32(reader["ID"]));
            }
            return ids;
        }
        public async Task<User?> GetByIdAsync(int id)
        {
            using var connection = new FbConnection(_connectionString);
            await connection.OpenAsync();

            var query = "SELECT ID, USERNAME, ROLE, PATIENT_ID, DOCTOR_ID FROM USERS WHERE ID = @Id";
            using var command = new FbCommand(query, connection);
            command.Parameters.AddWithValue("@Id", id);

            using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return new User
                {
                    Id = Convert.ToInt32(reader["ID"]),
                    Username = reader["USERNAME"].ToString()!,
                    Role = reader["ROLE"].ToString()!,
                    PatientId = reader["PATIENT_ID"] == DBNull.Value ? null : Convert.ToInt32(reader["PATIENT_ID"]),
                    DoctorId = reader["DOCTOR_ID"] == DBNull.Value ? null : Convert.ToInt32(reader["DOCTOR_ID"])
                };
            }
            return null;
        }
    }
}