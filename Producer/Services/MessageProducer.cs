using RabbitMQ.Client;
using System.Text;
using System.Text.Json;
using Shared;

namespace Producer.Services
{
    public class MessageProducer : IDisposable
    {
        private readonly IConnection _connection;
        private readonly IModel _channel;

        public MessageProducer()
        {
            var factory = new ConnectionFactory { HostName = RabbitMqConstants.HostName, UserName = RabbitMqConstants.UserName, Password = RabbitMqConstants.Password };
            
            // In a real app, you'd want retry logic here because RabbitMQ might not be up yet when this starts.
            // For now, we'll rely on Docker Compose restart policies or manual sequencing, or add a simple wait.
            // However, wrapping this in a try-catch for the constructor is risky. 
            // Better to lazy load or handle connection in the Send method if it's broken.
            // But for simplicity of this demo:
            
            try 
            {
                _connection = factory.CreateConnection();
                _channel = _connection.CreateModel();
                _channel.QueueDeclare(queue: RabbitMqConstants.QueueName,
                                     durable: false,
                                     exclusive: false,
                                     autoDelete: false,
                                     arguments: null);
            }
            catch (Exception)
            {
                // Fallback for when running locally without docker or finding host
                // For the demo, we might want to just let it fail or log.
                // We'll re-attempt connection in the Send method if needed? No, keeping it simple.
                 factory.HostName = "localhost"; // Fallback for local testing
                 try {
                    _connection = factory.CreateConnection();
                    _channel = _connection.CreateModel();
                    _channel.QueueDeclare(queue: RabbitMqConstants.QueueName, durable: false, exclusive: false, autoDelete: false, arguments: null);
                 } catch { throw; }
            }
        }

        public void SendMessage<T>(T message)
        {
            var json = JsonSerializer.Serialize(message);
            var body = Encoding.UTF8.GetBytes(json);

            _channel.BasicPublish(exchange: "",
                                 routingKey: RabbitMqConstants.QueueName,
                                 basicProperties: null,
                                 body: body);
            Console.WriteLine($" [x] Sent {json}");
        }

        public void Dispose()
        {
            _channel?.Close();
            _connection?.Close();
        }
    }
}
