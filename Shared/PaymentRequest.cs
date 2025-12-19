using System;

namespace Shared
{
    public class PaymentRequest
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public decimal Amount { get; set; }
        public string Currency { get; set; } = "USD";
        public string FromAccount { get; set; }
        public string ToAccount { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }
}
