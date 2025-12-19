using Consumer;
using Consumer.Data;
using Consumer.Services;
using Microsoft.EntityFrameworkCore;
using Polly;

var builder = Host.CreateApplicationBuilder(args);

// Ensure DB is created on startup (simplification for demo)
// In a real app we'd adhere to text-book migration execution.
// Here we might need to do it after build.

builder.Services.AddDbContext<TransactionDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection") ?? 
    "Host=postgres;Port=5432;Database=transactiondb;Username=admin;Password=password"));

builder.Services.AddSingleton<TransactionProcessor>();
builder.Services.AddHostedService<Worker>();

var host = builder.Build();

// Auto-create DB
using (var scope = host.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<TransactionDbContext>();
    // Simple retry for DB connection on startup
    var policy = Policy.Handle<Exception>()
        .WaitAndRetry(5, retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)),
        (ex, time) => Console.WriteLine($"DB connection failed: {ex.Message}. Retrying..."));
        
    policy.Execute(() => {
        dbContext.Database.EnsureCreated();
    });
}

host.Run();
