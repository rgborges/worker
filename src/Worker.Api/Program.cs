using NATS.Client.Core;
using NATS.Client.JetStream;
using NATS.Client.JetStream.Models;
using Worker.Api.Hubs;
using Worker.Api.Infrastructure;
using Worker.Api.Workers;

var builder = WebApplication.CreateBuilder(args);

// NATS
builder.Services.AddSingleton<NatsConnection>(sp =>
{
    var url = builder.Configuration.GetValue<string>("Nats:Url") ?? "nats://localhost:4222";
    return new NatsConnection(new NatsOpts { Url = url });
});
builder.Services.AddSingleton<INatsConnection>(sp => sp.GetRequiredService<NatsConnection>());
builder.Services.AddSingleton<INatsJSContext>(sp =>
{
    var connection = sp.GetRequiredService<NatsConnection>();
    return new NatsJSContext(connection);
});

// SignalR
builder.Services.AddSignalR();

// Controllers
builder.Services.AddControllers();

// Background worker for notifications
builder.Services.AddHostedService<NotificacaoWorker>();

// CORS for Blazor WASM
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins(
                builder.Configuration.GetValue<string>("Blazor:Origin") ?? "https://localhost:7200")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

var app = builder.Build();

// Configure NATS JetStream streams
using (var scope = app.Services.CreateScope())
{
    var js = scope.ServiceProvider.GetRequiredService<INatsJSContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("NatsSetup");
    await NatsSetup.ConfigurarStreamsAsync(js, logger);
}

app.UseCors();
app.UseRouting();

app.MapControllers();
app.MapHub<ProcessamentoHub>("/hub/processamento");

app.Run();
