using Consumer.Data;
using Polly;
using Polly.Retry;
using Shared;
using Microsoft.EntityFrameworkCore;

namespace Consumer.Services
{
    public class TransactionProcessor
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly AsyncRetryPolicy _retryPolicy;

        public TransactionProcessor(IServiceScopeFactory scopeFactory)
        {
            _scopeFactory = scopeFactory;
            
            // Resilience: Retry 3 times with exponential backoff if DB is locked/unavailable
            _retryPolicy = Policy
                .Handle<Exception>()
                .WaitAndRetryAsync(3, retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)),
                    (exception, timeSpan, retryCount, context) =>
                    {
                        Console.WriteLine($"Database operation failed. Retry {retryCount} in {timeSpan.TotalSeconds}s. Error: {exception.Message}");
                    });
        }

        public async Task ProcessTransactionAsync(string message)
        {
            var paymentRequest = System.Text.Json.JsonSerializer.Deserialize<PaymentRequest>(message);
            
            if (paymentRequest == null) return;

            await _retryPolicy.ExecuteAsync(async () =>
            {
                using (var scope = _scopeFactory.CreateScope())
                {
                    var dbContext = scope.ServiceProvider.GetRequiredService<TransactionDbContext>();
                    // Check if exists to be idempotent (simple check)
                    var existing = await dbContext.PaymentRequests.FirstOrDefaultAsync(p => p.Id == paymentRequest.Id);
                    if (existing == null)
                    {
                        dbContext.PaymentRequests.Add(paymentRequest);
                        await dbContext.SaveChangesAsync();
                        Console.WriteLine($" [v] Processed payment {paymentRequest.Id} for {paymentRequest.Amount} {paymentRequest.Currency}");
                    }
                    else
                    {
                         Console.WriteLine($" [!] Duplicate payment {paymentRequest.Id} skipped.");
                    }
                }
            });
        }
    }
}
