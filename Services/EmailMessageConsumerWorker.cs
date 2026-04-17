using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace BilliardsBooking.API.Services
{
    public class EmailMessageConsumerWorker : BackgroundService
    {
        private static readonly TimeSpan ReconnectDelay = TimeSpan.FromSeconds(10);
        private readonly IRabbitMqConnectionFactory _connectionFactory;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<EmailMessageConsumerWorker> _logger;
        private IConnection? _connection;
        private IModel? _channel;

        public EmailMessageConsumerWorker(
            IRabbitMqConnectionFactory connectionFactory,
            IServiceScopeFactory scopeFactory,
            ILogger<EmailMessageConsumerWorker> logger)
        {
            _connectionFactory = connectionFactory;
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("EmailMessageConsumerWorker started.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ConsumeLoopAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "EmailMessageConsumerWorker lost RabbitMQ connection. Retrying in {DelaySeconds} seconds.", ReconnectDelay.TotalSeconds);
                    await Task.Delay(ReconnectDelay, stoppingToken);
                }
                finally
                {
                    _channel?.Dispose();
                    _channel = null;
                    _connection?.Dispose();
                    _connection = null;
                }
            }

            _logger.LogInformation("EmailMessageConsumerWorker stopped.");
        }

        public override Task StopAsync(CancellationToken cancellationToken)
        {
            _channel?.Close();
            _connection?.Close();
            return base.StopAsync(cancellationToken);
        }

        private async Task ConsumeLoopAsync(CancellationToken cancellationToken)
        {
            _connection = _connectionFactory.CreateConnection();
            _channel = _connection.CreateModel();
            _connectionFactory.EnsureTopology(_channel);
            _channel.BasicQos(0, 1, false);

            var connectionClosed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

            _connection.ConnectionShutdown += (_, _) => connectionClosed.TrySetResult();
            _channel.CallbackException += (_, args) =>
            {
                if (args.Exception != null)
                {
                    connectionClosed.TrySetException(args.Exception);
                }
            };

            var consumer = new AsyncEventingBasicConsumer(_channel);
            consumer.Received += async (_, eventArgs) =>
            {
                await HandleMessageAsync(eventArgs, cancellationToken);
            };

            _channel.BasicConsume(
                queue: _connectionFactory.Settings.QueueName,
                autoAck: false,
                consumer: consumer);

            _logger.LogInformation("EmailMessageConsumerWorker connected to RabbitMQ queue {QueueName}.", _connectionFactory.Settings.QueueName);

            await connectionClosed.Task.WaitAsync(cancellationToken);
        }

        private async Task HandleMessageAsync(BasicDeliverEventArgs eventArgs, CancellationToken cancellationToken)
        {
            if (_channel == null)
            {
                return;
            }

            var payload = Encoding.UTF8.GetString(eventArgs.Body.ToArray());
            var retryCount = GetRetryCount(eventArgs.BasicProperties?.Headers);
            EmailMessage? message = null;

            try
            {
                message = JsonSerializer.Deserialize<EmailMessage>(payload);
                if (message == null)
                {
                    throw new InvalidOperationException("Email message payload is invalid.");
                }

                using var scope = _scopeFactory.CreateScope();
                var sender = scope.ServiceProvider.GetRequiredService<IEmailSenderService>();
                await sender.SendAsync(message.ToEmail, message.Subject, message.Body, cancellationToken);

                _channel.BasicAck(eventArgs.DeliveryTag, multiple: false);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Failed to process email message for {ToEmail} at retry {RetryCount}.",
                    message?.ToEmail ?? "unknown",
                    retryCount);

                if (retryCount >= _connectionFactory.Settings.MaxRetryCount)
                {
                    Publish(_connectionFactory.Settings.DeadLetterRoutingKey, payload, retryCount, ex.Message);
                }
                else
                {
                    PublishRetry(payload, retryCount + 1);
                }

                _channel.BasicAck(eventArgs.DeliveryTag, multiple: false);
            }
        }

        private void PublishRetry(string payload, int retryCount)
        {
            PublishToQueue(_connectionFactory.Settings.RetryQueueName, payload, retryCount, null);
        }

        private void Publish(string routingKey, string payload, int retryCount, string? error)
        {
            if (_channel == null)
            {
                return;
            }

            var props = _channel.CreateBasicProperties();
            props.Persistent = true;
            props.ContentType = "application/json";
            props.Headers = BuildHeaders(retryCount, error);

            _channel.BasicPublish(
                exchange: _connectionFactory.Settings.ExchangeName,
                routingKey: routingKey,
                basicProperties: props,
                body: Encoding.UTF8.GetBytes(payload));
        }

        private void PublishToQueue(string queueName, string payload, int retryCount, string? error)
        {
            if (_channel == null)
            {
                return;
            }

            var props = _channel.CreateBasicProperties();
            props.Persistent = true;
            props.ContentType = "application/json";
            props.Headers = BuildHeaders(retryCount, error);

            _channel.BasicPublish(
                exchange: string.Empty,
                routingKey: queueName,
                basicProperties: props,
                body: Encoding.UTF8.GetBytes(payload));
        }

        private static IDictionary<string, object> BuildHeaders(int retryCount, string? error)
        {
            var headers = new Dictionary<string, object>
            {
                ["retry-count"] = retryCount
            };

            if (!string.IsNullOrWhiteSpace(error))
            {
                headers["last-error"] = error;
            }

            return headers;
        }

        private static int GetRetryCount(IDictionary<string, object>? headers)
        {
            if (headers == null || !headers.TryGetValue("retry-count", out var value) || value == null)
            {
                return 0;
            }

            return value switch
            {
                byte retryByte => retryByte,
                sbyte retrySByte => retrySByte,
                short retryShort => retryShort,
                int retryInt => retryInt,
                long retryLong => (int)retryLong,
                byte[] retryBytes when int.TryParse(Encoding.UTF8.GetString(retryBytes), out var parsedRetryCount) => parsedRetryCount,
                _ => 0
            };
        }
    }
}
