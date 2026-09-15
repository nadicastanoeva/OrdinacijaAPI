using FirebirdSql.Data.FirebirdClient;
using Microsoft.Extensions.Configuration;
using OrdinacijaAPI.Models;

namespace OrdinacijaAPI.Repositories
{
    public interface IUserRepository
    {
        Task<User?> AuthenticateAsync(string username, string password);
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

            var query = "SELECT ID, USERNAME, PASSWORD, ROLE FROM USERS WHERE USERNAME = @Username AND PASSWORD = @Password";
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
                    Role = reader["ROLE"].ToString()!
                };
            }
            return null;
        }
    }
}