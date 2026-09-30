using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrdinacijaAPI.Models;
using OrdinacijaAPI.Repositories;
using System.Security.Claims;

namespace OrdinacijaAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ReviewsController : ControllerBase
    {
        private readonly IReviewRepository _reviewRepository;
        private readonly IAppointmentRepository _appointmentRepository;

        public ReviewsController(IReviewRepository reviewRepository, IAppointmentRepository appointmentRepository)
        {
            _reviewRepository = reviewRepository;
            _appointmentRepository = appointmentRepository;
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> CreateReview([FromBody] CreateReviewDto dto)
        {
            var patientId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(patientId))
            {
                return Unauthorized();
            }

            if (dto.Rating < 1 || dto.Rating > 5)
            {
                return BadRequest("Rating must be between 1 and 5.");
            }

            var appointment = await _appointmentRepository.GetByIdAsync(dto.AppointmentId);
            if (appointment == null)
            {
                return NotFound("Appointment not found.");
            }

            if (appointment.PatientId.ToString() != patientId)
            {
                return Forbid();
            }

            bool alreadyReviewed = await _reviewRepository.HasReviewForAppointmentAsync(dto.AppointmentId);
            if (alreadyReviewed)
            {
                return BadRequest("A review for this appointment already exists.");
            }

            var review = new Review
            {
                AppointmentId = dto.AppointmentId,
                PatientId = patientId,
                DoctorId = appointment.DoctorId.ToString(),
                Rating = dto.Rating,
                Comment = dto.Comment,
                IsAnonymous = dto.IsAnonymous,
                CreatedAt = DateTime.UtcNow
            };

            var createdReview = await _reviewRepository.AddReviewAsync(review);
            return Ok(createdReview);
        }

        [HttpGet("doctor/{doctorId}")]
        public async Task<IActionResult> GetDoctorReviews(string doctorId)
        {
            var summary = await _reviewRepository.GetDoctorRatingSummaryAsync(doctorId);
            return Ok(summary);
        }
    }
}