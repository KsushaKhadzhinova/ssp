using System.Text;
using System.Text.Json;

namespace OllamaClient;

// ====== Клиент REST API Ollama (Задание 2, "большой" вариант из методички) ======
public class OllamaApiClient
{
    private readonly HttpClient _httpClient;
    private readonly string _baseUrl;

    public OllamaApiClient(string baseUrl = "http://localhost:11434")
    {
        _baseUrl = baseUrl;
        _httpClient = new HttpClient();
        _httpClient.Timeout = TimeSpan.FromMinutes(5);   // генерация на CPU может быть долгой
    }

    /// <summary>Получить список всех установленных моделей (GET /api/tags)</summary>
    public async Task<List<string>> ListModelsAsync()
    {
        var response = await _httpClient.GetAsync($"{_baseUrl}/api/tags");
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(json);
        var models = document.RootElement.GetProperty("models");
        var modelNames = new List<string>();
        foreach (var model in models.EnumerateArray())
        {
            modelNames.Add(model.GetProperty("name").GetString());
        }
        return modelNames;
    }

    /// <summary>Сгенерировать ответ целиком (POST /api/generate, stream=false)</summary>
    public async Task<string> GenerateAsync(
        string model,
        string prompt,
        string systemPrompt = null,
        CancellationToken cancellationToken = default)
    {
        var request = new
        {
            model,
            prompt,
            system = systemPrompt,
            stream = false,
            options = new { temperature = 0.7 }
        };
        var json = JsonSerializer.Serialize(request);
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        var response = await _httpClient.PostAsync($"{_baseUrl}/api/generate", content, cancellationToken);
        response.EnsureSuccessStatusCode();
        var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
        using var document = JsonDocument.Parse(responseJson);
        return document.RootElement.GetProperty("response").GetString();
    }

    /// <summary>Сгенерировать ответ с потоковой передачей (stream=true): токены приходят по мере генерации</summary>
    public async IAsyncEnumerable<string> GenerateStreamAsync(
        string model,
        string prompt,
        string systemPrompt = null,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var request = new
        {
            model,
            prompt,
            system = systemPrompt,
            stream = true,
            options = new { temperature = 0.7 }
        };
        var json = JsonSerializer.Serialize(request);
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        // ResponseHeadersRead - не ждать конца ответа, читать поток сразу
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, $"{_baseUrl}/api/generate") { Content = content };
        using var response = await _httpClient.SendAsync(httpRequest, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();
        using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var reader = new StreamReader(stream);
        while (!reader.EndOfStream && !cancellationToken.IsCancellationRequested)
        {
            var line = await reader.ReadLineAsync(cancellationToken);   // каждая строка - отдельный JSON {"response":"..","done":false}
            if (string.IsNullOrWhiteSpace(line)) continue;
            using var document = JsonDocument.Parse(line);
            var responseText = document.RootElement.GetProperty("response").GetString();
            var done = document.RootElement.GetProperty("done").GetBoolean();
            if (!string.IsNullOrEmpty(responseText))
                yield return responseText;
            if (done) break;
        }
    }
}
