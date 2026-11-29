using System.Text.Json.Serialization;

namespace OllamaClient.Models
{
    // Модели ответов REST API (из методички)
    public class GenerateResponse
    {
        [JsonPropertyName("model")] public string Model { get; set; }
        [JsonPropertyName("response")] public string Response { get; set; }
        [JsonPropertyName("done")] public bool Done { get; set; }
        [JsonPropertyName("total_duration")] public long TotalDuration { get; set; }
        [JsonPropertyName("load_duration")] public long LoadDuration { get; set; }
        [JsonPropertyName("prompt_eval_duration")] public long PromptEvalDuration { get; set; }
        [JsonPropertyName("eval_duration")] public long EvalDuration { get; set; }
        [JsonPropertyName("eval_count")] public int EvalCount { get; set; }
    }

    public class ChatMessage
    {
        public string Role { get; set; }      // "system", "user", "assistant"
        public string Content { get; set; }
        public ChatMessage(string role, string content)
        {
            Role = role;
            Content = content;
        }
    }

    public class ChatRequest
    {
        public string Model { get; set; }
        public List<ChatMessage> Messages { get; set; }
        public bool Stream { get; set; }
        public ChatOptions Options { get; set; }
    }

    public class ChatOptions
    {
        public double Temperature { get; set; } = 0.7;
        public int? NumPredict { get; set; }
        public int? NumCtx { get; set; }
    }
}

namespace OllamaClient.Agents
{
    using OllamaClient.Models;

    // Конфигурация агента (Задание 3)
    public class AgentConfig
    {
        public string Model { get; set; } = "codellama:7b";
        public string SystemPrompt { get; set; }
        public double Temperature { get; set; } = 0.7;
        public int MaxTokens { get; set; } = 2048;
    }

    // Контекст агента: история сообщений и переменные (управление контекстом, Задание 5)
    public class AgentContext
    {
        public List<ChatMessage> Messages { get; set; } = new();
        public Dictionary<string, object> Variables { get; set; } = new();
    }
}
