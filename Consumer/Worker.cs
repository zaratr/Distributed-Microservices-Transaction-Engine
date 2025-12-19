using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using Shared;
using Consumer.Services;
using Polly;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Consumer
{
    public class Worker : BackgroundService
    {
        private readonly ILogger<Worker> _logger;
        private readonly TransactionProcessor _processor;
        private IConnection _connection;
        private IModel _channel;

        public Worker(ILogger<Worker> logger, TransactionProcessor processor)
        {
            _logger = logger;
            _processor = processor;
            InitializeRabbitMq();
        }

        private void InitializeRabbitMq()
        {
            var factory = new ConnectionFactory { HostName = RabbitMqConstants.HostName, UserName = RabbitMqConstants.UserName, Password = RabbitMqConstants.Password };
           
            // Simple retry for connection on startup
            var policy = Polly.Policy.Handle<Exception>()
                .WaitAndRetry(5, retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)), 
                (ex, time) => Console.WriteLine($"Could not connect to RabbitMQ: {ex.Message}. Retrying..."));

            try 
            {
                policy.Execute(() => {
                    _connection = factory.CreateConnection();
                    _channel = _connection.CreateModel();
                    _channel.QueueDeclare(queue: RabbitMqConstants.QueueName,
                                         durable: false,
                                         exclusive: false,
                                         autoDelete: false,
                                         arguments: null);
                });
            } 
            catch (Exception ex)
            {
                _logger.LogCritical(ex, "FATAL: Could not connect to RabbitMQ after retries.");
                // In production, we might want to crash here.
            }
        }

        protected override Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (_channel == null) return Task.CompletedTask;

            var consumer = new EventingBasicConsumer(_channel);
            consumer.Received += async (model, ea) =>
            {
                var body = ea.Body.ToArray();
                var message = Encoding.UTF8.GetString(body);
                _logger.LogInformation($" [x] Received {message}");

                try {
                     await _processor.ProcessTransactionAsync(message);
                }
                catch(Exception ex)
                {
                    _logger.LogError(ex, "Error processing message");
                }
            };

            _channel.BasicConsume(queue: RabbitMqConstants.QueueName,
                                 autoAck: true,
                                 consumer: consumer);

            return Task.CompletedTask;
        }

        public override void Dispose()
        {
            _channel?.Close();
            _connection?.Close();
            base.Dispose();
        }
    }
}
