// ═══════════════════════════════════════════════════════════════════════════════
// ИНСТРУКЦИЯ: Добавьте эти методы в интерфейс IAiService в файле IServices.cs
//             и новые DTO — в конец того же файла.
// ═══════════════════════════════════════════════════════════════════════════════

namespace EduMethodApp.Core.Interfaces;

// ─── Новые методы для IAiService ──────────────────────────────────────────────
// Вставьте эти сигнатуры внутрь существующего interface IAiService { ... }

/*

    // 1. Адаптивный тест
    Task<IReadOnlyList<GeneratedQuestion>> GenerateAdaptiveQuestionsAsync(
        IReadOnlyList<WeakTopicInfo> weakTopics,
        string topicContent,
        int count = 5,
        CancellationToken ct = default);

    // 2. Объяснение неправильного ответа
    Task<string> ExplainWrongAnswerAsync(
        string questionText,
        IReadOnlyList<string> options,
        int selectedIndex,
        int correctIndex,
        string? existingExplanation = null,
        CancellationToken ct = default);

    // 3. AI-резюме прогресса
    Task<string> GenerateWeeklyReportAsync(
        int topicsReadThisWeek,
        IReadOnlyList<WeeklyTopicStat> recentResults,
        CancellationToken ct = default);

    // 4. Флешкарты
    Task<IReadOnlyList<FlashcardDto>> GenerateFlashcardsAsync(
        string topicTitle,
        string topicContent,
        int count = 10,
        CancellationToken ct = default);

*/

// ─── Новые DTO (добавить в конец IServices.cs) ────────────────────────────────

// public record FlashcardDto(string Question, string Answer);
// public record WeakTopicInfo(string TopicTitle, double BestPercent, int Attempts);
// public record WeeklyTopicStat(string TopicTitle, double BestPercent, int Attempts);
