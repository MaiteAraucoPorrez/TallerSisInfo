using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Breaku.Application.Recomendaciones;
using Microsoft.Extensions.Logging;

namespace Breaku.Infrastructure.Services;

public sealed class EmparejadorTitulosLlm : IEmparejadorTitulos
{
    private const string EsquemaRespuesta = """
        {
          "type": "object",
          "properties": {
            "ids": { "type": "array", "items": { "type": "string" } }
          },
          "required": ["ids"],
          "additionalProperties": false
        }
        """;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _http;
    private readonly string _modelo;
    private readonly ILogger<EmparejadorTitulosLlm> _logger;

    public EmparejadorTitulosLlm(HttpClient http, string modelo, ILogger<EmparejadorTitulosLlm> logger)
    {
        _http = http;
        _modelo = modelo;
        _logger = logger;
    }

    public async Task<IReadOnlyList<string>> ElegirParecidosAsync(string entrada, IReadOnlyList<CandidatoTitulo> candidatos, CancellationToken ct = default)
    {
        var prompt = PromptEmparejador.Construir(entrada, candidatos);
        var cuerpo = new JsonObject
        {
            ["model"] = _modelo,
            ["messages"] = new JsonArray
            {
                new JsonObject { ["role"] = "system", ["content"] = prompt.Sistema },
                new JsonObject { ["role"] = "user", ["content"] = prompt.Usuario }
            },
            ["response_format"] = new JsonObject
            {
                ["type"] = "json_schema",
                ["json_schema"] = new JsonObject
                {
                    ["name"] = "titulos_parecidos",
                    ["strict"] = true,
                    ["schema"] = JsonNode.Parse(EsquemaRespuesta)
                }
            }
        };
        if (ExtractorActividadLlm.EsOpenAi(_http.BaseAddress)) cuerpo["reasoning_effort"] = "none";

        using var respuesta = await _http.PostAsJsonAsync("chat/completions", cuerpo, ct);
        if (!respuesta.IsSuccessStatusCode)
        {
            _logger.LogWarning("El LLM respondió {Estado} al emparejar títulos.", (int)respuesta.StatusCode);
            throw new HttpRequestException($"El LLM respondió {(int)respuesta.StatusCode}.");
        }

        using var doc = await JsonDocument.ParseAsync(await respuesta.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
        var opcion = doc.RootElement.GetProperty("choices")[0];
        var mensaje = opcion.GetProperty("message");
        if (mensaje.TryGetProperty("refusal", out var rechazo) && rechazo.ValueKind == JsonValueKind.String)
            throw new InvalidOperationException("El modelo se negó a responder.");
        if (opcion.GetProperty("finish_reason").GetString() != "stop")
            throw new InvalidOperationException("Respuesta incompleta del LLM.");

        var contenido = mensaje.GetProperty("content").GetString()
                        ?? throw new InvalidOperationException("El LLM respondió sin contenido.");
        var leida = JsonSerializer.Deserialize<RespuestaJson>(contenido, Json)
                    ?? throw new InvalidOperationException("La respuesta del LLM no es el JSON esperado.");
        return leida.Ids ?? [];
    }

    private sealed record RespuestaJson(List<string>? Ids);
}
