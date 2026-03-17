namespace Worker.Service.Data;

public class Job
{
    public string Id { get; set; } = string.Empty;
    public string Resultado { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CriadoEm { get; set; }
    public DateTime? FinalizadoEm { get; set; }
}
