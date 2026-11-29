using OllamaClient;
using OllamaClient.Agents;

// Лабораторная работа 8. Интеграция локальных LLM (Ollama) и интеллектуальных агентов.
// Режимы:  simple [n] | client | demo | main      (main = Задание 4 методички: A, B, C, D)
class Program
{
    // Модели по методичке; можно подменить переменными окружения (например, если скачана только llama3.2:1b)
    static readonly string CodeModel = Environment.GetEnvironmentVariable("LAB8_CODE_MODEL") ?? "codellama:7b";
    static readonly string ReviewModel = Environment.GetEnvironmentVariable("LAB8_REVIEW_MODEL") ?? "deepseek-coder:6.7b";

    static async Task Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        switch (args.Length > 0 ? args[0] : "main")
        {
            case "simple": await OllamaClient.Simple.SimpleDemo.Run(args); break;
            case "client": await ClientDemo(); break;
            case "demo": await AgentsDemo(); break;
            case "main": await Task4(); break;
            default: Console.WriteLine("Режимы: simple [n] | client | demo | main"); break;
        }
    }

    // ---------- Задание 2: демонстрация клиента REST API (список, обычная и потоковая генерация) ----------
    static async Task ClientDemo()
    {
        try
        {
            Console.WriteLine("Ollama API Client Demo");
            Console.WriteLine("======================\n");
            var client = new OllamaApiClient();
            Console.WriteLine("Fetching list of available models...");
            var models = await client.ListModelsAsync();
            if (models.Count == 0)
            {
                Console.WriteLine("No models found. Please install a model first (e.g., 'ollama pull llama2')");
                return;
            }
            Console.WriteLine($"Found {models.Count} model(s):");
            foreach (var model in models) Console.WriteLine($" - {model}");
            Console.WriteLine();
            var selectedModel = models.First();
            Console.WriteLine($"Generating response using model: {selectedModel}");
            Console.WriteLine("Prompt: Explain what is a neural network in one sentence\n");
            Console.WriteLine("--- Non-streaming response ---");
            var response = await client.GenerateAsync(selectedModel, "Explain what is a neural network in one sentence");
            Console.WriteLine(response + "\n");
            Console.WriteLine("--- Streaming response ---");
            Console.WriteLine("Prompt: Write a haiku about programming\n");
            await foreach (var chunk in client.GenerateStreamAsync(selectedModel, "Write a haiku about programming", cancellationToken: CancellationToken.None))
            {
                Console.Write(chunk);
            }
            Console.WriteLine("\n\nDemo completed successfully!");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
            Console.WriteLine("Make sure Ollama is running: ollama serve");
        }
    }

    // ---------- Задание 3: демонстрация агентов (длинный пример методички) ----------
    static async Task AgentsDemo()
    {
        Console.WriteLine("╔══════════════════════════════════════════════════════════╗");
        Console.WriteLine("║              Ollama Intelligent Agent Demo               ║");
        Console.WriteLine("╚══════════════════════════════════════════════════════════╝\n");
        try
        {
            var client = new OllamaApiClient();
            Console.WriteLine("🔍 Checking for available models...");
            var models = await client.ListModelsAsync();
            if (models.Count == 0) { Console.WriteLine("❌ No models found. Run: ollama pull codellama"); return; }
            Console.WriteLine($"✅ Found {models.Count} model(s): {string.Join(", ", models)}\n");
            // Выбираем кодовую модель, если есть
            var model = models.FirstOrDefault(m => m.Contains("code") || m.Contains("codellama")) ?? models.First();
            Console.WriteLine($"📦 Using model: {model}\n");

            // ====== DEMO 1: Code Assistant Agent ======
            Console.WriteLine("📝 DEMO 1: Code Assistant Agent\n");
            var codeAssistantConfig = new AgentConfig
            {
                Model = model,
                SystemPrompt = "You are an expert programming assistant. Provide clear, " +
                               "well-explained code examples with comments. Follow best " +
                               "practices and explain your reasoning."
            };
            var codeAssistant = new CodeAssistantAgent(client, codeAssistantConfig, "C#");
            var queries = new[]
            {
                "Write a C# method to calculate the Fibonacci sequence using recursion",
                "How do I read a CSV file in C# using LINQ?",
                "Create a simple REST API endpoint in ASP.NET Core that returns a list of users"
            };
            foreach (var query in queries)
            {
                Console.WriteLine($"👤 User: {query}\n");
                Console.WriteLine("🤖 Assistant: \n");
                Console.WriteLine(await codeAssistant.ProcessAsync(query));
                Console.WriteLine($"\n(сообщений в контексте: {codeAssistant.HistoryLength})");
                Console.WriteLine(new string('─', 80) + "\n");
            }

            // ====== DEMO 2: Code Review Agent ======
            Console.WriteLine("🔍 DEMO 2: Code Review Agent\n");
            var codeReviewer = new CodeReviewAgent(client, new AgentConfig
            {
                Model = model,
                SystemPrompt = "You are a senior software engineer specializing in code " +
                               "reviews. Be thorough, constructive, and provide actionable feedback."
            });
            var codeToReview = @"
public class Calculator
{
    public int Add(string numbers)
    {
        if (string.IsNullOrEmpty(numbers)) return 0;
        var parts = numbers.Split(',');
        var sum = 0;
        for (int i = 0; i < parts.Length; i++) { sum += int.Parse(parts[i]); }
        return sum;
    }
    public int Divide(int a, int b) { return a / b; }
}";
            Console.WriteLine("📄 Code to Review:\n```csharp" + codeToReview + "\n```\n");
            Console.WriteLine("🔎 Review Results:\n");
            Console.WriteLine(await codeReviewer.ProcessAsync(codeToReview));

            // ====== DEMO 3: Interactive Session (только если есть ввод с клавиатуры) ======
            if (!Console.IsInputRedirected)
            {
                Console.WriteLine("\n💬 DEMO 3: Interactive Session (введите 'exit' для выхода)\n");
                var interactive = new CodeAssistantAgent(client, codeAssistantConfig);
                while (true)
                {
                    Console.Write("👤 You: ");
                    var userInput = Console.ReadLine();
                    if (string.IsNullOrWhiteSpace(userInput) || userInput.ToLower() == "exit") { Console.WriteLine("👋 Goodbye!"); break; }
                    Console.WriteLine("\n🤖 Assistant: \n");
                    Console.WriteLine(await interactive.ProcessAsync(userInput));
                    Console.WriteLine("\n" + new string('─', 80) + "\n");
                }
            }
            Console.WriteLine("\nDemo Completed Successfully!");
        }
        catch (HttpRequestException ex)
        {
            Console.WriteLine($"\n❌ ERROR: Cannot connect to Ollama server: {ex.Message}");
            Console.WriteLine("Run 'ollama serve' and install a model: ollama pull codellama");
        }
    }

    // ---------- Задание 4: точка входа (A - генерация, B - агент, C - потоковая передача с системным промптом, D - конвейер) ----------
    static async Task Task4()
    {
        Console.WriteLine("========================================");
        Console.WriteLine("КЛИЕНТ ЛОКАЛЬНОЙ LLM OLLAMA");
        Console.WriteLine("========================================\n");
        var client = new OllamaApiClient();

        // Проверка запущен ли Ollama
        try
        {
            var models = await client.ListModelsAsync();
            Console.WriteLine("✓ Подключено к Ollama. Доступные модели:");
            foreach (var model in models) Console.WriteLine($" - {model}");
            Console.WriteLine();
        }
        catch (Exception ex)
        {
            Console.WriteLine("✗ Ошибка подключения к Ollama.");
            Console.WriteLine($"  {ex.Message}");
            Console.WriteLine("  Убедитесь, что Ollama запущен на localhost:11434");
            return;
        }

        // ============================================
        // ЗАДАНИЕ A: Базовая генерация кода
        // ============================================
        Console.WriteLine("=== ЗАДАНИЕ A: Генерация кода ===\n");
        var prompt = "Напишите C# метод для поиска максимального элемента в массиве";
        Console.WriteLine($"Промпт: {prompt}\n");
        Console.WriteLine("Ответ:");
        await foreach (var token in client.GenerateStreamAsync(
            CodeModel,
            prompt,
            "Вы — эксперт-разработчик на C#. Предоставляйте чистый, эффективный код с комментариями."))
        {
            Console.Write(token);
        }
        Console.WriteLine("\n");

        // ============================================
        // ЗАДАНИЕ B: Интеллектуальный агент
        // ============================================
        Console.WriteLine("=== ЗАДАНИЕ B: Агент-помощник по коду ===\n");
        var config = new AgentConfig
        {
            Model = CodeModel,
            SystemPrompt = @"Вы — эксперт-разработчик на C#.
Предоставляйте краткий, чистый и эффективный код.
Всегда включайте комментарии, объясняющие ваш код.
Предлагайте лучшие практики и паттерны проектирования, где это уместно.",
            Temperature = 0.7
        };
        var assistant = new CodeAssistantAgent(client, config);
        var codePrompt = "Создайте C# класс, реализующий потокобезопасный паттерн Singleton";
        Console.WriteLine($"Пользователь: {codePrompt}\n");
        var response = await assistant.ProcessAsync(codePrompt);
        Console.WriteLine("Ассистент:");
        Console.WriteLine(response + "\n");

        // ============================================
        // ЗАДАНИЕ C: Потоковая передача с системным промптом
        // ============================================
        Console.WriteLine("=== ЗАДАНИЕ C: Потоковая передача с системным промптом ===\n");
        var systemPrompt = @"Вы — полезный ревьювер кода.
Анализируйте код на:
1. Логические ошибки
2. Проблемы производительности
3. Нарушения стиля кода
4. Уязвимости безопасности
Предоставляйте конструктивную обратную связь.";
        var codeReviewPrompt = @"public int CalculateAverage(int[] numbers) {
    int sum = 0;
    for (int i = 0; i <= numbers.Length; i++) {
        sum += numbers[i];
    }
    return sum / numbers.Length;
}";
        Console.WriteLine("Код для проверки:\n" + codeReviewPrompt + "\n");
        Console.WriteLine("Ревью:");
        await foreach (var token in client.GenerateStreamAsync(ReviewModel, codeReviewPrompt, systemPrompt))
        {
            Console.Write(token);
        }
        Console.WriteLine("\n");

        // ============================================
        // ЗАДАНИЕ D: Конвейер агентов
        // ============================================
        Console.WriteLine("=== ЗАДАНИЕ D: Конвейер агентов ===\n");
        var pipelineConfig = new AgentConfig { Model = CodeModel, SystemPrompt = "Вы — эксперт по генерации кода." };
        var reviewConfig = new AgentConfig { Model = ReviewModel, SystemPrompt = "Вы — эксперт по ревью кода." };
        var pipeline = new AgentPipeline();
        pipeline.AddAgent(new CodeAssistantAgent(client, pipelineConfig));
        pipeline.AddAgent(new CodeReviewAgent(client, reviewConfig));
        var pipelinePrompt = """
            Напишите C# метод для вычисления последовательности Фибоначчи с использованием рекурсии.
            Включите правильную обработку ошибок и документацию.
            """;
        Console.WriteLine($"Пользователь: {pipelinePrompt}\n");
        var result = await pipeline.ProcessAsync(pipelinePrompt);
        Console.WriteLine("Финальный результат:");
        Console.WriteLine(result);
    }
}
