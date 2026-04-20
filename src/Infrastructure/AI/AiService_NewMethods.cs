// Файл: src/Infrastructure/AI/AiService_NewMethods.cs
// Это partial-класс — добавьте "partial" к объявлению класса AiService в AiService.cs
// и скопируйте этот файл рядом.
//
// В AiService.cs измените объявление с:
//   public class AiService : IAiService
// на:
//   public partial class AiService : IAiService
//
// Также добавьте в AiService.cs вспомогательный метод GenerateQuestionsFromPromptAsync
// (вынесите логику парсинга JSON из GenerateQuestionsAsync в отдельный private-метод):
//
//   private async Task<IReadOnlyList<GeneratedQuestion>> GenerateQuestionsFromPromptAsync(
//       string prompt, CancellationToken ct)
//   {
//       var json = await CompleteAsync(prompt, ct);
//       try
//       {
//           var clean = json.Trim().TrimStart('`').TrimEnd('`');
//           if (clean.StartsWith("json")) clean = clean[4..].Trim();
//           var list = JsonSerializer.Deserialize<List<GeneratedQuestionDto>>(clean, _json);
//           return list?.Select(d => new GeneratedQuestion(d.Text, d.Options, d.CorrectIndex, d.Explanation)).ToList()
//                  ?? new List<GeneratedQuestion>();
//       }
//       catch (Exception ex)
//       {
//           _logger.LogWarning(ex, "Failed to parse generated questions JSON");
//           return new List<GeneratedQuestion>();
//       }
//   }

using System.Text.Json;
using EduMethodApp.Core.Interfaces;
using EduMethodApp.Core.Models;
using Microsoft.Extensions.Logging;

namespace EduMethodApp.Infrastructure.AI;

public partial class AiService
{
    // ── 1. Адаптивный тест ────────────────────────────────────────────────────

    public Task<IReadOnlyList<GeneratedQuestion>> GenerateAdaptiveQuestionsAsync(
        IReadOnlyList<WeakTopicInfo> weakTopics,
        string topicContent,
        int count = 5,
        CancellationToken ct = default)
    {
        var weakList = weakTopics.Count > 0
            ? string.Join(", ", weakTopics.Select(t => $"«{t.TopicTitle}» ({t.BestPercent:F0}%, попыток: {t.Attempts})"))
            : "нет данных";

        var content = topicContent.Length > 2000 ? topicContent[..2000] : topicContent;

        var prompt =
            $"Студент слабее всего справляется со следующими темами: {weakList}.\n\n" +
            $"Сгенерируй {count} тестовых вопросов, которые целенаправленно проверяют " +
            $"именно эти слабые места. Вопросы должны быть конкретными и практическими.\n\n" +
            $"Содержание темы:\n{content}\n\n" +
            $"Верни ответ строго в JSON-формате без пояснений:\n{QuestionsJsonSchema}";

        return GenerateQuestionsFromPromptAsync(prompt, ct);
    }

    // ── 2. Объяснение неправильного ответа ───────────────────────────────────

    public Task<string> ExplainWrongAnswerAsync(
        string questionText,
        IReadOnlyList<string> options,
        int selectedIndex,
        int correctIndex,
        string? existingExplanation = null,
        CancellationToken ct = default)
    {
        var selected = selectedIndex >= 0 && selectedIndex < options.Count
            ? options[selectedIndex] : "—";
        var correct = correctIndex >= 0 && correctIndex < options.Count
            ? options[correctIndex] : "—";

        var hint = string.IsNullOrWhiteSpace(existingExplanation)
            ? ""
            : $"\n\nПодсказка из учебника: {existingExplanation}";

        var prompt =
            $"Студент ответил неправильно на вопрос теста.\n\n" +
            $"Вопрос: {questionText}\n" +
            $"Ответ студента: {selected}\n" +
            $"Правильный ответ: {correct}{hint}\n\n" +
            $"Объясни понятно и кратко (3-5 предложений), почему ответ студента " +
            $"неверный и что именно нужно знать для правильного ответа. " +
            $"Тон дружелюбный и поддерживающий — не осуждай, помоги разобраться.";

        return CompleteAsync(prompt, ct);
    }

    // ── 3. Еженедельное AI-резюме прогресса ───────────────────────────────────

    public Task<string> GenerateWeeklyReportAsync(
        int topicsReadThisWeek,
        IReadOnlyList<WeeklyTopicStat> recentResults,
        CancellationToken ct = default)
    {
        var stats = recentResults.Count > 0
            ? string.Join("\n", recentResults.Select(r =>
                $"  • {r.TopicTitle}: лучший результат {r.BestPercent:F0}%, попыток {r.Attempts}"))
            : "  • Тесты на этой неделе не проходились";

        var weakest = recentResults
            .OrderBy(r => r.BestPercent)
            .FirstOrDefault();

        var recommendation = weakest is not null && weakest.BestPercent < 80
            ? $"Рекомендую повторить тему «{weakest.TopicTitle}» (результат {weakest.BestPercent:F0}%)."
            : "Все темы усвоены хорошо — можно двигаться дальше.";

        var prompt =
            $"Ты — мотивирующий учебный наставник. Напиши короткое еженедельное резюме прогресса студента.\n\n" +
            $"На этой неделе изучено тем: {topicsReadThisWeek}\n" +
            $"Результаты тестов:\n{stats}\n\n" +
            $"Требования к резюме:\n" +
            $"- 3-4 предложения, не больше\n" +
            $"- Похвали за конкретные достижения\n" +
            $"- {recommendation}\n" +
            $"- Тон: дружелюбный, конкретный, мотивирующий, без пафоса\n" +
            $"- Обращение: «ты» (неформально)";

        return CompleteAsync(prompt, ct);
    }

    // ── 4. Флешкарты ─────────────────────────────────────────────────────────

    // JSON-схема для флешкарт
    private const string FlashcardsJsonSchema =
        "[\n" +
        "  {\n" +
        "    \"question\": \"Что такое ...?\",\n" +
        "    \"answer\": \"Краткий ответ (1-2 предложения)\"\n" +
        "  }\n" +
        "]";

    public async Task<IReadOnlyList<FlashcardDto>> GenerateFlashcardsAsync(
        string topicTitle,
        string topicContent,
        int count = 10,
        CancellationToken ct = default)
    {
        var content = topicContent.Length > 2000 ? topicContent[..2000] : topicContent;

        var prompt =
            $"Создай {count} флешкарт по теме «{topicTitle}».\n\n" +
            $"Содержание:\n{content}\n\n" +
            $"Требования:\n" +
            $"- Каждая карточка — чёткий вопрос и краткий ответ (1-2 предложения)\n" +
            $"- Вопросы разнообразные: определения, примеры, «зачем нужно», «чем отличается»\n" +
            $"- Верни строго JSON без пояснений и markdown-разметки:\n{FlashcardsJsonSchema}";

        var json = await CompleteAsync(prompt, ct);

        try
        {
            var clean = json.Trim().TrimStart('`').TrimEnd('`');
            if (clean.StartsWith("json")) clean = clean[4..].Trim();

            var list = JsonSerializer.Deserialize<List<FlashcardRawDto>>(clean, _json);
            return list?.Select(d => new FlashcardDto(d.Question, d.Answer)).ToList()
                   ?? new List<FlashcardDto>();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to parse flashcards JSON");
            return new List<FlashcardDto>();
        }
    }

    // ── Вспомогательные ───────────────────────────────────────────────────────

    private record FlashcardRawDto(string Question, string Answer);
}
