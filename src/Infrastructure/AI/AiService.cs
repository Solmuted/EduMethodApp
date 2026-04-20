using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using EduMethodApp.Core.Interfaces;
using EduMethodApp.Core.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EduMethodApp.Infrastructure.AI;

// ─── Configuration ────────────────────────────────────────────────────────────

public class AiOptions
{
    public const string Section = "AI";
    public string BaseUrl { get; set; } = "https://api.groq.com/openai/v1";
    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = "llama3-8b-8192";
    public int MaxRetries { get; set; } = 2;
    public int CacheHoursDefault { get; set; } = 24;
    public bool EnableCache { get; set; } = true;
}

// ─── OpenAI-compatible request/response DTOs ──────────────────────────────────

file record ChatMessage(string role, string content);
file record ChatRequest(string model, IReadOnlyList<ChatMessage> messages, int max_tokens = 1500, double temperature = 0.7);
file record ChatChoice(ChatMessage message);
file record ChatResponse(IReadOnlyList<ChatChoice> choices);

// ─── AI Service ───────────────────────────────────────────────────────────────

/// <summary>
/// Connects to an OpenAI-compatible endpoint (Groq / OpenAI / Ollama).
/// Includes caching, retry with exponential back-off, and offline fallback.
/// Hard 15-second timeout per request prevents infinite loading.
/// </summary>
public partial class AiService : IAiService
{
    private readonly HttpClient _http;
    private readonly IAiCacheRepository _cache;
    private readonly AiOptions _opts;
    private readonly ILogger<AiService> _logger;

    private static readonly JsonSerializerOptions _json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public AiService(
        HttpClient http,
        IAiCacheRepository cache,
        IOptions<AiOptions> opts,
        ILogger<AiService> logger)
    {
        _http = http;
        _cache = cache;
        _opts = opts.Value;
        _logger = logger;
    }

    // ── Public API ────────────────────────────────────────────────────────────

    public Task<string> GenerateSummaryAsync(string topicTitle, string topicContent, CancellationToken ct = default)
    {
        // Trim content to avoid huge prompts
        var content = topicContent.Length > 3000 ? topicContent[..3000] : topicContent;
        var prompt = $"""
            Ты — помощник преподавателя. Создай краткий конспект темы на русском языке.
            
            Тема: {topicTitle}
            
            Содержание:
            {content}
            
            Требования к конспекту:
            - Выдели 3-5 ключевых понятий
            - Кратко объясни каждое (1-2 предложения)
            - Добавь 1-2 практических примера
            - Итоговый объём: 150-250 слов
            - Без лишних вступлений — сразу по делу
            """;
        return CompleteAsync(prompt, ct);
    }

    public Task<string> AnswerQuestionAsync(string question, string? context, CancellationToken ct = default)
    {
        var ctx = string.IsNullOrWhiteSpace(context) ? "" : $"\n\nКонтекст:\n{context}";
        var prompt = $"Ты — помощник студента СПО. Ответь на вопрос чётко и понятно.{ctx}\n\nВопрос: {question}";
        return CompleteAsync(prompt, ct);
    }

    public async Task<string> AnswerWithHistoryAsync(
        IReadOnlyList<(string Role, string Text)> history,
        CancellationToken ct = default)
    {
        // Ограничиваем историю последними 10 сообщениями, чтобы не превысить
        // контекстное окно модели (8192 токенов для llama3-8b-8192).
        const int maxHistory = 10;
        var trimmed = history.Count > maxHistory
            ? history.Skip(history.Count - maxHistory).ToList()
            : history;

        // Кэширование для многооборотных диалогов нецелесообразно —
        // используем SendMultiTurnAsync напрямую.
        return await RetryAsync(() => SendMultiTurnAsync(trimmed, ct), ct);
    }

    public Task<string> ExplainTermAsync(string term, CancellationToken ct = default)
    {
        var prompt = $"Объясни термин «{term}» простым языком для студента СПО. Приведи пример использования.";
        return CompleteAsync(prompt, ct);
    }

    // JSON schema example — kept as a constant to avoid interpolated raw-string conflicts
    private const string QuestionsJsonSchema =
        "[\n" +
        "  {\n" +
        "    \"text\": \"Текст вопроса\",\n" +
        "    \"options\": [\"Вариант A\", \"Вариант B\", \"Вариант C\", \"Вариант D\"],\n" +
        "    \"correctIndex\": 0,\n" +
        "    \"explanation\": \"Пояснение к правильному ответу\"\n" +
        "  }\n" +
        "]";

    public async Task<IReadOnlyList<GeneratedQuestion>> GenerateQuestionsAsync(
        string topicContent, int count = 5, CancellationToken ct = default)
    {
        var content = topicContent.Length > 2000 ? topicContent[..2000] : topicContent;
        var prompt =
            $"Сгенерируй {count} тестовых вопросов по теме. Верни ответ строго в JSON-формате без пояснений.\n\n" +
            $"Содержание темы:\n{content}\n\n" +
            $"Формат JSON:\n{QuestionsJsonSchema}";

        var json = await CompleteAsync(prompt, ct);
        try
        {
            var clean = json.Trim().TrimStart('`').TrimEnd('`');
            if (clean.StartsWith("json")) clean = clean[4..].Trim();

            var list = JsonSerializer.Deserialize<List<GeneratedQuestionDto>>(clean, _json);
            var items = list?.Select(d => new GeneratedQuestion(d.Text, d.Options, d.CorrectIndex, d.Explanation)).ToList();
            return items ?? new List<GeneratedQuestion>();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to parse generated questions JSON");
            return new List<GeneratedQuestion>();
        }
    }

    // ── Core: Cached + Retry completion ───────────────────────────────────────

    private async Task<IReadOnlyList<GeneratedQuestion>> GenerateQuestionsFromPromptAsync(
        string prompt, CancellationToken ct)
    {
        var json = await CompleteAsync(prompt, ct);
        try
        {
            var clean = json.Trim().TrimStart('`').TrimEnd('`');
            if (clean.StartsWith("json")) clean = clean[4..].Trim();
            var list = JsonSerializer.Deserialize<List<GeneratedQuestionDto>>(clean, _json);
            return list?.Select(d => new GeneratedQuestion(d.Text, d.Options, d.CorrectIndex, d.Explanation)).ToList()
                   ?? new List<GeneratedQuestion>();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to parse generated questions JSON");
            return new List<GeneratedQuestion>();
        }
    }

    private async Task<string> CompleteAsync(string prompt, CancellationToken ct)
    {
        if (_opts.EnableCache)
        {
            var hash = ComputeHash(prompt);
            var cached = await _cache.GetByHashAsync(hash, ct);
            if (cached is not null)
            {
                _logger.LogDebug("AI cache hit for hash {Hash}", hash);
                return cached.Response;
            }
        }

        var response = await RetryAsync(() => SendRequestAsync(prompt, ct), ct);

        if (_opts.EnableCache && !response.StartsWith("⚠️"))
        {
            await _cache.SetAsync(new AiCacheEntry
            {
                PromptHash = ComputeHash(prompt),
                Prompt = prompt.Length > 500 ? prompt[..500] + "…" : prompt,
                Response = response,
                ExpiresAt = DateTime.Now.AddHours(_opts.CacheHoursDefault)
            }, ct);
        }

        return response;
    }

    private async Task<string> SendRequestAsync(string prompt, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(_opts.ApiKey))
            return GetOfflineFallback(prompt);

        // Hard 15-second timeout per request — no more infinite loading
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(15));

        var request = new ChatRequest(
            _opts.Model,
            [new ChatMessage("user", prompt)],
            max_tokens: 1500);

        using var req = new HttpRequestMessage(HttpMethod.Post, "chat/completions")
        {
            Content = JsonContent.Create(request, options: _json)
        };
        req.Headers.Authorization = new("Bearer", _opts.ApiKey);

        using var resp = await _http.SendAsync(req, timeoutCts.Token);
        resp.EnsureSuccessStatusCode();

        var chat = await resp.Content.ReadFromJsonAsync<ChatResponse>(_json, timeoutCts.Token);
        return chat?.choices[0].message.content ?? string.Empty;
    }

    private async Task<string> SendMultiTurnAsync(
        IReadOnlyList<(string Role, string Text)> history,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(_opts.ApiKey))
            return GetOfflineFallback(string.Empty);

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(15));

        var messages = history
            .Select(h => new ChatMessage(h.Role, h.Text))
            .ToList();

        var request = new ChatRequest(_opts.Model, messages, max_tokens: 1500);

        using var req = new HttpRequestMessage(HttpMethod.Post, "chat/completions")
        {
            Content = JsonContent.Create(request, options: _json)
        };
        req.Headers.Authorization = new("Bearer", _opts.ApiKey);

        using var resp = await _http.SendAsync(req, timeoutCts.Token);
        resp.EnsureSuccessStatusCode();

        var chat = await resp.Content.ReadFromJsonAsync<ChatResponse>(_json, timeoutCts.Token);
        return chat?.choices[0].message.content ?? string.Empty;
    }

    private async Task<string> RetryAsync(Func<Task<string>> action, CancellationToken ct)
    {
        for (int attempt = 1; attempt <= _opts.MaxRetries; attempt++)
        {
            try
            {
                return await action();
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                _logger.LogWarning("AI request timed out on attempt {Attempt}", attempt);
                if (attempt >= _opts.MaxRetries) break;
                await Task.Delay(TimeSpan.FromSeconds(1), ct);
            }
            catch (HttpRequestException ex) when (
                ex.StatusCode.HasValue &&
                (int)ex.StatusCode.Value >= 400 &&
                (int)ex.StatusCode.Value < 500)
            {
                // 4xx = client error: wrong URL, invalid API key, bad model — do NOT retry
                _logger.LogError(ex, "AI request failed with {Status} — not retrying (check BaseUrl/ApiKey/Model in appsettings.json)",
                    ex.StatusCode);
                return GetOfflineFallback(string.Empty);
            }
            catch (Exception ex) when (attempt < _opts.MaxRetries && !ct.IsCancellationRequested)
            {
                var delay = TimeSpan.FromSeconds(attempt);
                _logger.LogWarning(ex, "AI request attempt {Attempt} failed. Retrying in {Delay}s", attempt, delay.TotalSeconds);
                await Task.Delay(delay, ct);
            }
        }

        _logger.LogError("All AI retry attempts exhausted. Returning offline fallback.");
        return GetOfflineFallback(string.Empty);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static string ComputeHash(string input)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes)[..32];
    }

    private static string GetOfflineFallback(string _)
        => "⚠️ ИИ-ассистент недоступен.\n\n" +
           "Получите бесплатный API-ключ на console.groq.com и вставьте его в appsettings.json → поле \"ApiKey\".";

    private record GeneratedQuestionDto(string Text, List<string> Options, int CorrectIndex, string? Explanation);
}
