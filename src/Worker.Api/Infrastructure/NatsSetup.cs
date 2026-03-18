using NATS.Client.JetStream;
using NATS.Client.JetStream.Models;

namespace Worker.Api.Infrastructure;

public static class NatsSetup
{
    public static async Task ConfigurarStreamsAsync(INatsJSContext js, ILogger logger, CancellationToken ct = default)
    {
        const int maxRetries = 5;

        for (var attempt = 1; attempt <= maxRetries; attempt++)
        {
            try
            {
                await js.CreateOrUpdateStreamAsync(
                    new StreamConfig("PROCESSAMENTO", ["processamento.>"])
                    {
                        Storage = StreamConfigStorage.File,
                        Retention = StreamConfigRetention.Workqueue,
                        MaxAge = TimeSpan.FromDays(7)
                    }, ct);

                logger.LogInformation("NATS JetStream stream 'PROCESSAMENTO' is ready.");
                return;
            }
            catch (Exception ex) when (attempt < maxRetries)
            {
                logger.LogWarning(ex,
                    "Failed to configure NATS JetStream (attempt {Attempt}/{Max}). Retrying in 3s...",
                    attempt, maxRetries);
                await Task.Delay(3000, ct);
            }
        }
    }
}
