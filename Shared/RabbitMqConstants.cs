namespace Shared
{
    public static class RabbitMqConstants
    {
        public const string HostName = "rabbitmq"; // Docker service name
        public const string QueueName = "payment_requests";
        public const string UserName = "guest";
        public const string Password = "guest";
    }
}
