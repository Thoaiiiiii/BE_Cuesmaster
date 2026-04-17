using System.Text;
using System.Text.Json;
using BilliardsBooking.API.Enums;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace BilliardsBooking.API.Services
{
    public class RabbitMqSettings
    {
        public string HostName { get; set; } = "localhost";
        public int Port { get; set; } = 5672;
        public string UserName { get; set; } = "guest";
        public string Password { get; set; } = "guest";
        public string VirtualHost { get; set; } = "/";
        public string ExchangeName { get; set; } = "cuemasters.email";
        public string QueueName { get; set; } = "cuemasters.email.send";
        public string RetryQueueName { get; set; } = "cuemasters.email.retry";
        public string DeadLetterQueueName { get; set; } = "cuemasters.email.dead";
        public string RoutingKey { get; set; } = "email.send";
        public string DeadLetterRoutingKey { get; set; } = "email.dead";
        public int RetryDelayMilliseconds { get; set; } = 60000;
        public int MaxRetryCount { get; set; } = 5;
    }

    public class EmailMessage
    {
        public EmailMessageType Type { get; set; } = EmailMessageType.ReservationConfirmed;
        public string ToEmail { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
    }

    public interface IRabbitMqConnectionFactory
    {
        IConnection CreateConnection();
        RabbitMqSettings Settings { get; }
        void EnsureTopology(IModel channel);
    }

    public class RabbitMqConnectionFactory : IRabbitMqConnectionFactory
    {
        private readonly ConnectionFactory _connectionFactory;

        public RabbitMqConnectionFactory(IOptions<RabbitMqSettings> options)
        {
            Settings = options.Value;
            _connectionFactory = new ConnectionFactory
            {
                HostName = Settings.HostName,
                Port = Settings.Port,
                UserName = Settings.UserName,
                Password = Settings.Password,
                VirtualHost = Settings.VirtualHost,
                DispatchConsumersAsync = true
            };
        }

        public RabbitMqSettings Settings { get; }

        public IConnection CreateConnection()
        {
            return _connectionFactory.CreateConnection();
        }

        public void EnsureTopology(IModel channel)
        {
            channel.ExchangeDeclare(Settings.ExchangeName, ExchangeType.Direct, durable: true);

            channel.QueueDeclare(Settings.QueueName, durable: true, exclusive: false, autoDelete: false);
            channel.QueueBind(Settings.QueueName, Settings.ExchangeName, Settings.RoutingKey);

            channel.QueueDeclare(
                Settings.RetryQueueName,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: new Dictionary<string, object>
                {
                    ["x-dead-letter-exchange"] = Settings.ExchangeName,
                    ["x-dead-letter-routing-key"] = Settings.RoutingKey,
                    ["x-message-ttl"] = Settings.RetryDelayMilliseconds
                });

            channel.QueueDeclare(Settings.DeadLetterQueueName, durable: true, exclusive: false, autoDelete: false);
            channel.QueueBind(Settings.DeadLetterQueueName, Settings.ExchangeName, Settings.DeadLetterRoutingKey);
        }
    }

    public interface IEmailMessagePublisher
    {
        Task PublishReservationConfirmationAsync(
            string toEmail,
            string customerName,
            Guid reservationId,
            DateTime bookingDate,
            TimeSpan startTime,
            TimeSpan endTime,
            TableType tableType,
            CancellationToken cancellationToken = default);
    }

    public class RabbitMqEmailMessagePublisher : IEmailMessagePublisher
    {
        private readonly IRabbitMqConnectionFactory _connectionFactory;

        public RabbitMqEmailMessagePublisher(IRabbitMqConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public Task PublishReservationConfirmationAsync(
            string toEmail,
            string customerName,
            Guid reservationId,
            DateTime bookingDate,
            TimeSpan startTime,
            TimeSpan endTime,
            TableType tableType,
            CancellationToken cancellationToken = default)
        {
            var safeName = string.IsNullOrWhiteSpace(customerName) ? "Customer" : customerName.Trim();
            var message = new EmailMessage
            {
                Type = EmailMessageType.ReservationConfirmed,
                ToEmail = toEmail.Trim(),
                Subject = $"CueMasters reservation confirmed #{reservationId.ToString()[..8]}",
                Body = $"""
Hello {safeName},

Your CueMasters reservation has been confirmed.

Reservation ID: {reservationId}
Date: {bookingDate:yyyy-MM-dd}
Time: {startTime:hh\:mm} - {endTime:hh\:mm}
Table type: {tableType}

Thank you for booking with CueMasters.
"""
            };

            using var connection = _connectionFactory.CreateConnection();
            using var channel = connection.CreateModel();
            _connectionFactory.EnsureTopology(channel);

            var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message));
            var properties = channel.CreateBasicProperties();
            properties.Persistent = true;
            properties.ContentType = "application/json";
            properties.Headers = new Dictionary<string, object>
            {
                ["retry-count"] = 0
            };

            cancellationToken.ThrowIfCancellationRequested();
            channel.BasicPublish(
                exchange: _connectionFactory.Settings.ExchangeName,
                routingKey: _connectionFactory.Settings.RoutingKey,
                basicProperties: properties,
                body: body);

            return Task.CompletedTask;
        }
    }
}
