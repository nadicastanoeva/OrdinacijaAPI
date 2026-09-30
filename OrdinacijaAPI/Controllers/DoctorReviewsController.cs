using Microsoft.AspNetCore.Mvc;
using OrdinacijaAPI.Models;
using OrdinacijaAPI.Repositories;

namespace OrdinacijaAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Produces("application/json")]
    public class DoctorReviewsController : ControllerBase
    {
        private readonly IDoctorReviewRepository _reviewRepository;
        private readonly IAppointmentRepository _appointmentRepository;
        private readonly IUserRepository _userRepository;
        private readonly INotificationRepository _notificationRepository;

        public DoctorReviewsController(
            IDoctorReviewRepository reviewRepository,
            IAppointmentRepository appointmentRepository,
            IUserRepository userRepository,
            INotificationRepository notificationRepository)
        {
            _reviewRepository = reviewRepository;
            _appointmentRepository = appointmentRepository;
            _userRepository = userRepository;
            _notificationRepository = notificationRepository;
        }

        private string CallerRole => Request.Headers["X-User-Role"].ToString();

        private bool IsAdministrator() =>
            string.Equals(CallerRole, Roles.Administrator, StringComparison.OrdinalIgnoreCase);

        private bool IsPatient() =>
            string.Equals(CallerRole, Roles.Patient, StringComparison.OrdinalIgnoreCase);

        private async Task<int?> GetCallerPatientIdAsync()
        {
            if (!int.TryParse(Request.Headers["X-User-Id"], out var userId)) return null;
            var user = await _userRepository.GetByIdAsync(userId);
            return user?.PatientId;
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] DoctorReviewCreateDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            if (!IsPatient())
                return StatusCode(StatusCodes.Status403Forbidden, new { message = "Only patients can review doctors." });

            var appointment = await _appointmentRepository.GetByIdAsync(dto.AppointmentId);
            if (appointment == null)
                return NotFound(new { message = "Appointment not found." });

            var callerPatientId = await GetCallerPatientIdAsync();
            if (callerPatientId == null || callerPatientId.Value != appointment.PatientId)
                return StatusCode(StatusCodes.Status403Forbidden, new { message = "You can only review your own appointments." });

            if (!string.Equals(appointment.Status, "Completed", StringComparison.OrdinalIgnoreCase))
                return BadRequest(new { message = "You can review a doctor only after the appointment has been completed." });

            if (await _reviewRepository.ExistsForAppointmentAsync(appointment.Id))
                return Conflict(new { message = "You have already reviewed this appointment." });

            var review = new DoctorReview
            {
                AppointmentId = appointment.Id,
                DoctorId = appointment.DoctorId,
                PatientId = appointment.PatientId,
                Rating = dto.Rating,
                ReviewText = dto.ReviewText,
                IsAnonymous = dto.IsAnonymous
            };

            int newId = await _reviewRepository.CreateAsync(review);

            await NotifyDoctorAsync(appointment, dto.Rating, hasText: !string.IsNullOrWhiteSpace(dto.ReviewText));

            return Ok(new { id = newId, message = "Thank you! Your review has been saved." });
        }

        [HttpGet("doctor/{doctorId}")]
        public async Task<IActionResult> GetByDoctor(int doctorId)
        {
            return Ok(await _reviewRepository.GetByDoctorAsync(doctorId));
        }

        [HttpGet("summaries")]
        public async Task<IActionResult> GetSummaries()
        {
            return Ok(await _reviewRepository.GetAllSummariesAsync());
        }

        [HttpGet("doctor/{doctorId}/summary")]
        public async Task<IActionResult> GetSummary(int doctorId)
        {
            return Ok(await _reviewRepository.GetSummaryAsync(doctorId));
        }

        [HttpGet("appointment/{appointmentId}")]
        public async Task<IActionResult> GetByAppointment(int appointmentId)
        {
            var review = await _reviewRepository.GetByAppointmentIdAsync(appointmentId);
            if (review == null) return NotFound();

            var callerPatientId = await GetCallerPatientIdAsync();
            bool isOwner = IsPatient() && callerPatientId.HasValue && callerPatientId.Value == review.PatientId;
            if (!isOwner)
                return StatusCode(StatusCodes.Status403Forbidden, new { message = "You can only view your own review here." });

            return Ok(review);
        }

        [HttpGet("patient/{patientId}/appointments")]
        public async Task<IActionResult> GetReviewedAppointmentIds(int patientId)
        {
            var callerPatientId = await GetCallerPatientIdAsync();
            bool isOwner = IsPatient() && callerPatientId.HasValue && callerPatientId.Value == patientId;
            if (!isOwner && !IsAdministrator())
                return StatusCode(StatusCodes.Status403Forbidden, new { message = "Not allowed." });

            return Ok(await _reviewRepository.GetReviewedAppointmentIdsAsync(patientId));
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> SoftDelete(int id)
        {
            if (!IsAdministrator())
                return StatusCode(StatusCodes.Status403Forbidden, new { message = "Only administrators can delete reviews." });

            var deleted = await _reviewRepository.SoftDeleteAsync(id);
            if (!deleted) return NotFound(new { message = "Review not found." });
            return NoContent();
        }

        private async Task NotifyDoctorAsync(Appointment appointment, int rating, bool hasText)
        {
            try
            {
                await _notificationRepository.CreateAsync(new Notification
                {
                    DoctorId = appointment.DoctorId,
                    Title = "New patient review",
                    Message = hasText
                        ? $"You received a new {rating}-star review with a comment."
                        : $"You received a new {rating}-star rating.",
                    Type = NotificationTypes.Info
                });
            }
            catch
            {
            }
        }
    }
}