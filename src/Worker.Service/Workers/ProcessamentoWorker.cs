using NATS.Client.JetStream;
using NATS.Client.JetStream.Models;
using Worker.Service.Data;
using Worker.Shared.Models;

namespace Worker.Service.Workers;

public class ProcessamentoWorker : BackgroundService
{
    private readonly INatsJSContext _js;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ProcessamentoWorker> _logger;

    public ProcessamentoWorker(
        INatsJSContext js,
        IServiceScopeFactory scopeFactory,
        ILogger<ProcessamentoWorker> logger)
    {
        _js = js;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Wait briefly for the stream to be ready
        await Task.Delay(2000, stoppingToken);

        var consumer = await _js.CreateOrUpdateConsumerAsync("PROCESSAMENTO",
            new ConsumerConfig("worker-group")
            {
                FilterSubject = "processamento.solicitado",
                AckPolicy = ConsumerConfigAckPolicy.Explicit,
                MaxDeliver = 3,
                AckWait = TimeSpan.FromMinutes(2)
            }, stoppingToken);

        _logger.LogInformation("ProcessamentoWorker started, consuming jobs...");

        await foreach (var msg in consumer.ConsumeAsync<JobSolicitado>(cancellationToken: stoppingToken))
        {
            try
            {
                var job = msg.Data!;
                _logger.LogInformation("Processing job {JobId}...", job.JobId);

                // Simulate heavy processing
                var resultado = await ProcessarDadosAsync(job.Payload, stoppingToken);

                // Persist in PostgreSQL
                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                await db.Jobs.AddAsync(new Job
                {
                    Id = job.JobId,
                    Resultado = resultado,
                    Status = "Concluido",
                    CriadoEm = job.CriadoEm,
                    FinalizadoEm = DateTime.UtcNow
                }, stoppingToken);
                await db.SaveChangesAsync(stoppingToken);

                // Publish completion event
                await _js.PublishAsync(
                    subject: "processamento.concluido",
                    data: new JobConcluido { JobId = job.JobId, Resultado = resultado },
                    cancellationToken: stoppingToken);

                await msg.AckAsync(cancellationToken: stoppingToken);
                _logger.LogInformation("Job {JobId} completed successfully.", job.JobId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing job. Sending NAK for retry...");
                await msg.NakAsync(cancellationToken: stoppingToken);
            }
        }
    }

    private static async Task<string> ProcessarDadosAsync(string payload, CancellationToken ct)
    {
        // Simulate heavy processing work
        await Task.Delay(3000, ct);
        return $"Processed: {payload} at {DateTime.UtcNow:O}";
    }
}
