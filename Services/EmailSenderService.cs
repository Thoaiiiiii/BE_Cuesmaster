using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;

namespace BilliardsBooking.API.Services
{
    public class EmailSettings
    {
        public bool Enabled { get; set; }
        public string Host { get; set; } = string.Empty;
        public int Port { get; set; } = 587;
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string FromEmail { get; set; } = string.Empty;
        public string? FromName { get; set; }
        public bool UseSsl { get; set; } = true;
    }

    public interface IEmailSenderService
    {
        bool IsEnabled { get; }
        Task SendAsync(string toEmail, string subject, string body, CancellationToken cancellationToken = default);
    }

    public class SmtpEmailSenderService : IEmailSenderService
    {
        private readonly EmailSettings _settings;

        public SmtpEmailSenderService(IOptions<EmailSettings> options)
        {
            _settings = options.Value;
        }

        public bool IsEnabled =>
            _settings.Enabled &&
            !string.IsNullOrWhiteSpace(_settings.Host) &&
            !string.IsNullOrWhiteSpace(_settings.FromEmail);

        public async Task SendAsync(string toEmail, string subject, string body, CancellationToken cancellationToken = default)
        {
            if (!IsEnabled)
            {
                throw new InvalidOperationException("Email sending is not configured.");
            }

            using var message = new MailMessage
            {
                From = new MailAddress(_settings.FromEmail, _settings.FromName),
                Subject = subject,
                Body = body,
                IsBodyHtml = false
            };
            message.To.Add(toEmail);

            using var client = new SmtpClient(_settings.Host, _settings.Port)
            {
                EnableSsl = _settings.UseSsl
            };

            if (!string.IsNullOrWhiteSpace(_settings.Username))
            {
                client.Credentials = new NetworkCredential(_settings.Username, _settings.Password);
            }

            cancellationToken.ThrowIfCancellationRequested();
            await client.SendMailAsync(message, cancellationToken);
        }
    }
}
