using Microsoft.AspNetCore.SignalR;
using NATS.Client.JetStream;
using NATS.Client.JetStream.Models;
using Worker.Api.Hubs;
using Worker.Shared.Models;

namespace Worker.Api.Workers;

public class NotificacaoWorker : BackgroundService
{
    private readonly INatsJSContext _js;
    private readonly IHubContext<ProcessamentoHub> _hub;
    private readonly ILogger<NotificacaoWorker> _logger;

    public NotificacaoWorker(
        INatsJSContext js,
        IHubContext<ProcessamentoHub> hub,
        ILogger<NotificacaoWorker> logger)
    {
        _js = js;
        _hub = hub;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Wait briefly for the stream to be ready
        await Task.Delay(2000, stoppingToken);

        var consumer = await _js.CreateOrUpdateConsumerAsync("PROCESSAMENTO",
            new ConsumerConfig("notificador")
            {
                FilterSubject = "processamento.concluido",
                AckPolicy = ConsumerConfigAckPolicy.Explicit
            }, stoppingToken);

        _logger.LogInformation("NotificacaoWorker started, listening for completed jobs...");

        await foreach (var msg in consumer.ConsumeAsync<JobConcluido>(cancellationToken: stoppingToken))
        {
            var job = msg.Data!;
            _logger.LogInformation("Job {JobId} completed, notifying clients...", job.JobId);

            await _hub.Clients.All.SendAsync(
                "JobConcluido", job.JobId, job.Resultado, stoppingToken);

            await msg.AckAsync(cancellationToken: stoppingToken);
        }
    }
}
