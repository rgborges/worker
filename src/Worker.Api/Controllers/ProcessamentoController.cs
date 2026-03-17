using Microsoft.AspNetCore.Mvc;
using NATS.Client.JetStream;
using Worker.Shared.Models;

namespace Worker.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProcessamentoController : ControllerBase
{
    private readonly INatsJSContext _js;

    public ProcessamentoController(INatsJSContext js) => _js = js;

    [HttpPost]
    public async Task<IActionResult> Solicitar([FromBody] ProcessamentoRequest request)
    {
        var jobId = Guid.NewGuid().ToString();

        var evento = new JobSolicitado
        {
            JobId = jobId,
            Payload = request.Dados,
            CriadoEm = DateTime.UtcNow
        };

        await _js.PublishAsync(
            subject: "processamento.solicitado",
            data: evento);

        return Ok(jobId);
    }
}
