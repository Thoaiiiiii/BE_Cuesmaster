using BilliardsBooking.API.Enums;

namespace BilliardsBooking.API.DTOs
{
    public class EmailMessage
    {
        public string ToEmail { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
    }

    public class TestEmailRequest
    {
        public string ToEmail { get; set; } = string.Empty;
        public string? CustomerName { get; set; }
        public DateTime? BookingDate { get; set; }
        public TimeSpan? StartTime { get; set; }
        public TimeSpan? EndTime { get; set; }
        public string? TableType { get; set; }
    }

    public class EmailStatusResponse
    {
        public bool IsEnabled { get; set; }
        public string Message { get; set; } = string.Empty;
    }

    public class EmailPublishResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public string? ToEmail { get; set; }
    }
}
