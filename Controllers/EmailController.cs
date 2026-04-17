using System.Security.Claims;
using BilliardsBooking.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using BilliardsBooking.API.DTOs;
using BilliardsBooking.API.Enums;

namespace BilliardsBooking.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class EmailController : ControllerBase
    {
        private readonly IEmailMessagePublisher _publisher;
        private readonly IEmailSenderService _emailSenderService;
        private readonly ILogger<EmailController> _logger;

        public EmailController(
            IEmailMessagePublisher publisher,
            IEmailSenderService emailSenderService,
            ILogger<EmailController> logger)
        {
            _publisher = publisher;
            _emailSenderService = emailSenderService;
            _logger = logger;
        }

        /// <summary>
        /// Send test reservation confirmation email via queue
        /// </summary>
        [HttpPost("send-test")]
        [AllowAnonymous]
        public async Task<IActionResult> SendTestEmail([FromBody] TestEmailRequest request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            if (string.IsNullOrWhiteSpace(request.ToEmail))
            {
                return BadRequest(new { Message = "ToEmail is required." });
            }

            try
            {
                await _publisher.PublishReservationConfirmationAsync(
                    toEmail: request.ToEmail,
                    customerName: request.CustomerName ?? "Customer",
                    reservationId: Guid.NewGuid(),
                    bookingDate: request.BookingDate ?? DateTime.UtcNow,
                    startTime: request.StartTime ?? new TimeSpan(14, 0, 0),
                    endTime: request.EndTime ?? new TimeSpan(15, 0, 0),
                    tableType: Enum.TryParse<TableType>(request.TableType ?? "Pool", out var type) ? type : TableType.Pool);

                _logger.LogInformation("Test email published for {ToEmail}", request.ToEmail);
                return Ok(new { Message = "Test reservation confirmation email published to queue successfully.", ToEmail = request.ToEmail });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to publish test email for {ToEmail}", request.ToEmail);
                return StatusCode(500, new { Message = "Failed to publish email message." });
            }
        }

        /// <summary>
        /// Send email directly (bypass queue)
        /// </summary>
        [HttpPost("send-direct")]
        [AllowAnonymous]
        public async Task<IActionResult> SendDirectEmail([FromBody] BilliardsBooking.API.DTOs.EmailMessage emailMessage)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            if (string.IsNullOrWhiteSpace(emailMessage.ToEmail))
            {
                return BadRequest(new { Message = "ToEmail is required." });
            }

            if (!_emailSenderService.IsEnabled)
            {
                return StatusCode(503, new { Message = "Email service is not configured." });
            }

            try
            {
                await _emailSenderService.SendAsync(
                    emailMessage.ToEmail,
                    emailMessage.Subject,
                    emailMessage.Body);

                _logger.LogInformation("Direct email sent to {ToEmail}", emailMessage.ToEmail);
                return Ok(new { Message = "Email sent successfully.", ToEmail = emailMessage.ToEmail });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send direct email to {ToEmail}", emailMessage.ToEmail);
                return StatusCode(500, new { Message = "Failed to send email." });
            }
        }

        /// <summary>
        /// Check email service status
        /// </summary>
        [HttpGet("status")]
        [AllowAnonymous]
        public IActionResult GetEmailServiceStatus()
        {
            return Ok(new
            {
                IsEnabled = _emailSenderService.IsEnabled,
                Message = _emailSenderService.IsEnabled ? "Email service is active." : "Email service is disabled."
            });
        }
    }
}