namespace Worker.Shared.Models;

public class JobSolicitado
{
    public string JobId { get; set; } = string.Empty;
    public string Payload { get; set; } = string.Empty;
    public DateTime CriadoEm { get; set; }
}
