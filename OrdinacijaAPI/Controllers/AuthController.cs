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
        private readonly IPatientRepository _patientRepository;
        private readonly IDoctorRepository _doctorRepository;

        public AuthController(IUserRepository userRepository, IPatientRepository patientRepository, IDoctorRepository doctorRepository)
        {
            _userRepository = userRepository;
            _patientRepository = patientRepository;
            _doctorRepository = doctorRepository;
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
                Role = user.Role,
                PatientId = user.PatientId,
                DoctorId = user.DoctorId
            });
        }


        [HttpPost("register/patient")]
        public async Task<IActionResult> RegisterPatient([FromBody] PatientRegisterDto model)
        {
            if (string.IsNullOrWhiteSpace(model.FirstName) || string.IsNullOrWhiteSpace(model.LastName) ||
                string.IsNullOrWhiteSpace(model.Embg) || string.IsNullOrWhiteSpace(model.Password))
            {
                return BadRequest(new { message = "First name, last name, EMBG and password are required." });
            }

            if (model.Password.Length < 6)
            {
                return BadRequest(new { message = "Password must be at least 6 characters." });
            }

            var embg = model.Embg.Trim();
            var firstName = model.FirstName.Trim();
            var lastName = model.LastName.Trim();

            var existingPatients = await _patientRepository.GetAllAsync();
            var existingPatient = existingPatients.FirstOrDefault(p => p.Embg == embg);

            int patientId;
            bool createdNewPatient = false;

            if (existingPatient != null)
            {
                // Pacientot vekje postoi vo bazata (dodaden od doktor/admin).
                // Dozvoli kreiranje akaunt samo ako imeto i prezimeto se sovpagjaat.
                bool nameMatches =
                    string.Equals(existingPatient.FirstName?.Trim(), firstName, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(existingPatient.LastName?.Trim(), lastName, StringComparison.OrdinalIgnoreCase);

                if (!nameMatches)
                {
                    return BadRequest(new { message = "The details do not match the patient record with this EMBG. Please check the first name, last name and EMBG." });
                }

                int existingId = existingPatient.Id ?? 0;

                if (await _userRepository.PatientHasAccountAsync(existingId))
                {
                    return BadRequest(new { message = "This patient already has an account. Please sign in." });
                }

                patientId = existingId;
            }
            else
            {
                try
                {
                    var patient = new Patient
                    {
                        FirstName = firstName,
                        LastName = lastName,
                        Embg = embg,
                        Phone = model.Phone ?? string.Empty,
                        Email = model.Email ?? string.Empty
                    };
                    patientId = await _patientRepository.CreateAsync(patient);
                    createdNewPatient = true;
                }
                catch (Exception ex)
                {
                    return StatusCode(500, new { message = "Failed to create patient record: " + ex.Message });
                }
            }

            try
            {
                var username = await _userRepository.GenerateUsernameAsync(model.FirstName, model.LastName);

                var newUserId = await _userRepository.CreateUserAsync(new User
                {
                    Username = username,
                    Password = model.Password,
                    Role = "Patient",
                    PatientId = patientId
                });

                return Ok(new { Id = newUserId, Username = username, Role = "Patient", PatientId = patientId });
            }
            catch (Exception ex)
            {
                // Brishi go pacientot samo ako go sozdadovme vo ovoj povik
                if (createdNewPatient)
                {
                    await _patientRepository.DeleteAsync(patientId);
                }
                return StatusCode(500, new { message = "Failed to create user account: " + ex.Message });
            }
        }

        [HttpPost("register/doctor")]
        public async Task<IActionResult> RegisterDoctor([FromBody] DoctorRegisterDto model)
        {
            if (string.IsNullOrWhiteSpace(model.FirstName) || string.IsNullOrWhiteSpace(model.LastName) ||
                string.IsNullOrWhiteSpace(model.Password))
            {
                return BadRequest(new { message = "First name, last name and password are required." });
            }

            var doctor = new Doctor
            {
                FirstName = model.FirstName.Trim(),
                LastName = model.LastName.Trim(),
                Specialty = model.Specialty ?? string.Empty,
                WorkStartTime = model.WorkStartTime,
                WorkEndTime = model.WorkEndTime,
                WorkDays = model.WorkDays ?? "1,2,3,4,5",
                Phone = model.Phone
            };
            var newDoctorId = await _doctorRepository.CreateAsync(doctor);

            var username = await _userRepository.GenerateUsernameAsync(model.FirstName, model.LastName);

            var newUserId = await _userRepository.CreateUserAsync(new User
            {
                Username = username,
                Password = model.Password,
                Role = "Doctor",
                DoctorId = newDoctorId
            });

            return Ok(new { Id = newUserId, Username = username, Role = "Doctor", DoctorId = newDoctorId });
        }
    }
}