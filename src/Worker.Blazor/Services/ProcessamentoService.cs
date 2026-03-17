using System.Net.Http.Json;
using Worker.Shared.Models;

namespace Worker.Blazor.Services;

public class ProcessamentoService
{
    private readonly HttpClient _http;

    public ProcessamentoService(HttpClient http) => _http = http;

    public async Task<string?> SolicitarProcessamentoAsync(ProcessamentoRequest request)
    {
        var response = await _http.PostAsJsonAsync("/api/processamento", request);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<string>();
    }
}
