using NATS.Client.JetStream;
using NATS.Client.JetStream.Models;

namespace Worker.Api.Infrastructure;

public static class NatsSetup
{
    public static async Task ConfigurarStreamsAsync(INatsJSContext js)
    {
        await js.CreateStreamAsync(new StreamConfig("PROCESSAMENTO", ["processamento.>"])
        {
            Storage = StreamConfigStorage.File,
            Retention = StreamConfigRetention.Workqueue,
            MaxAge = TimeSpan.FromDays(7)
        });
    }
}
