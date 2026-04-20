using EduMethodApp.Core.Enums;
using EduMethodApp.Core.Models;

namespace EduMethodApp.Core.Interfaces;

// ─── Repository Interfaces ────────────────────────────────────────────────────

public interface IRepository<T> where T : BaseEntity
{
    Task<T?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<T>> GetAllAsync(CancellationToken ct = default);
    Task<T> AddAsync(T entity, CancellationToken ct = default);
    Task UpdateAsync(T entity, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}

public interface IModuleResourceRepository
{
    Task<IReadOnlyList<ModuleResource>> GetByModuleAsync(int moduleId, CancellationToken ct = default);
    Task<ModuleResource> AddAsync(ModuleResource resource, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}

public interface IModuleRepository : IRepository<Module>
{
    Task<IReadOnlyList<Module>> GetModulesWithSectionsAsync(CancellationToken ct = default);
}

public interface ITopicRepository : IRepository<Topic>
{
    Task<Topic?> GetWithQuestionsAsync(int topicId, CancellationToken ct = default);
    Task<IReadOnlyList<Topic>> SearchAsync(string query, CancellationToken ct = default);
    Task<IReadOnlyList<Topic>> SearchByIdsAsync(IReadOnlyList<int> ids, CancellationToken ct = default);
    /// <summary>Все темы у которых есть вопросы, с разделом и модулем для группировки.</summary>
    Task<IReadOnlyList<Topic>> GetAllWithQuestionsAsync(CancellationToken ct = default);
}

public interface ITestResultRepository : IRepository<TestResult>
{
    Task<IReadOnlyList<TestResult>> GetByUserAsync(int userId, CancellationToken ct = default);
    Task<IReadOnlyList<TestResult>> GetByTopicAsync(int topicId, CancellationToken ct = default);
    /// <summary>Удалить все результаты пользователя из БД.</summary>
    Task DeleteByUserAsync(int userId, CancellationToken ct = default);
}

public interface IAiCacheRepository
{
    Task<AiCacheEntry?> GetByHashAsync(string hash, CancellationToken ct = default);
    Task SetAsync(AiCacheEntry entry, CancellationToken ct = default);
    Task CleanupExpiredAsync(CancellationToken ct = default);
}

public interface IConspectusRepository
{
    Task<IReadOnlyList<Conspectus>> GetAllAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Conspectus>> SearchAsync(string query, CancellationToken ct = default);
    Task<IReadOnlyList<Conspectus>> GetByModuleAsync(int moduleId, CancellationToken ct = default);
    Task<IReadOnlyList<Conspectus>> GetByTopicAsync(int topicId, CancellationToken ct = default);
    Task<IReadOnlyList<Conspectus>> GetTopPopularAsync(int count = 5, CancellationToken ct = default);
    Task<IReadOnlyList<Conspectus>> GetNewestAsync(int count = 5, CancellationToken ct = default);
    Task IncrementDownloadAsync(int id, CancellationToken ct = default);
}

// ─── Service Interfaces ───────────────────────────────────────────────────────

public interface IAiService
{
    Task<string> GenerateSummaryAsync(string topicTitle, string topicContent, CancellationToken ct = default);

    /// <summary>
    /// Однооборотный вопрос с необязательным контекстом (используется в TopicViewModel).
    /// </summary>
    Task<string> AnswerQuestionAsync(string question, string? context = null, CancellationToken ct = default);

    /// <summary>
    /// Многооборотный диалог: передаётся история сообщений [(role, text), ...].
    /// Используется в AiTutorViewModel для поддержки контекста беседы.
    /// </summary>
    Task<string> AnswerWithHistoryAsync(IReadOnlyList<(string Role, string Text)> history, CancellationToken ct = default);

    Task<string> ExplainTermAsync(string term, CancellationToken ct = default);
    Task<IReadOnlyList<GeneratedQuestion>> GenerateQuestionsAsync(string topicContent, int count = 5, CancellationToken ct = default);

    Task<IReadOnlyList<GeneratedQuestion>> GenerateAdaptiveQuestionsAsync(
        IReadOnlyList<WeakTopicInfo> weakTopics,
        string topicContent,
        int count = 5,
        CancellationToken ct = default);

    Task<string> ExplainWrongAnswerAsync(
        string questionText,
        IReadOnlyList<string> options,
        int selectedIndex,
        int correctIndex,
        string? existingExplanation = null,
        CancellationToken ct = default);

    Task<string> GenerateWeeklyReportAsync(
        int topicsReadThisWeek,
        IReadOnlyList<WeeklyTopicStat> recentResults,
        CancellationToken ct = default);

    Task<IReadOnlyList<FlashcardDto>> GenerateFlashcardsAsync(
        string topicTitle,
        string topicContent,
        int count = 10,
        CancellationToken ct = default);
}

public interface ITestService
{
    Task<TestSession> StartSessionAsync(int topicId, int userId, CancellationToken ct = default);
    Task<TestResult> SubmitAnswersAsync(TestSession session, IReadOnlyDictionary<int, List<int>> answers, CancellationToken ct = default);
    Task<IReadOnlyList<TestResult>> GetHistoryAsync(int userId, CancellationToken ct = default);
}

public interface ISearchService
{
    Task<IReadOnlyList<SearchResult>> SearchAsync(string query, CancellationToken ct = default);
}

public interface IThemeService
{
    AppTheme CurrentTheme { get; }
    void SetTheme(AppTheme theme);
    event EventHandler<AppTheme> ThemeChanged;
}

// ─── DTOs ─────────────────────────────────────────────────────────────────────

public record GeneratedQuestion(
    string Text,
    IReadOnlyList<string> Options,
    int CorrectIndex,
    string? Explanation
);

public record TestSession(
    int TopicId,
    int UserId,
    IReadOnlyList<Question> Questions,
    DateTime StartedAt
);

public record SearchResult(
    int TopicId,
    string TopicTitle,
    string SectionTitle,
    string ModuleTitle,
    string Snippet,
    double Relevance
);

// ─── New DTOs for AI features ──────────────────────────────────────────────────
public record FlashcardDto(string Question, string Answer);
public record WeakTopicInfo(string TopicTitle, double BestPercent, int Attempts);
public record WeeklyTopicStat(string TopicTitle, double BestPercent, int Attempts);
