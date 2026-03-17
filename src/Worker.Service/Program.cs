using Microsoft.EntityFrameworkCore;
using NATS.Client.Core;
using NATS.Client.JetStream;
using Worker.Service.Data;
using Worker.Service.Workers;

var builder = Host.CreateApplicationBuilder(args);

// NATS
var natsUrl = builder.Configuration.GetValue<string>("Nats:Url") ?? "nats://localhost:4222";
builder.Services.AddSingleton<NatsConnection>(_ => new NatsConnection(new NatsOpts { Url = natsUrl }));
builder.Services.AddSingleton<INatsConnection>(sp => sp.GetRequiredService<NatsConnection>());
builder.Services.AddSingleton<INatsJSContext>(sp =>
{
    var connection = sp.GetRequiredService<NatsConnection>();
    return new NatsJSContext(connection);
});

// PostgreSQL + EF Core
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Postgres")));

// Worker
builder.Services.AddHostedService<ProcessamentoWorker>();

var host = builder.Build();

// Ensure database is created
using (var scope = host.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.EnsureCreatedAsync();
}

host.Run();
