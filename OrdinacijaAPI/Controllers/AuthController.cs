using Microsoft.AspNetCore.Mvc;
using OrdinacijaAPI.Models;
using OrdinacijaAPI.Repositories;

namespace OrdinacijaAPI.Controllers
{
    [Route("api/auth")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IUserRepository _userRepository;

        public AuthController(IUserRepository userRepository)
        {
            _userRepository = userRepository;
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginDto model)
        {
            if (string.IsNullOrWhiteSpace(model.Username) || string.IsNullOrWhiteSpace(model.Password))
            {
                return BadRequest(new { message = "Please enter both username and password." });
            }

            var user = await _userRepository.AuthenticateAsync(model.Username, model.Password);

            if (user == null)
            {
                return Unauthorized(new { message = "Invalid username or password." });
            }

            return Ok(new
            {
                Id = user.Id,
                Username = user.Username,
                Role = user.Role
            });
        }
    }
}