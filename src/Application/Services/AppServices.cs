using EduMethodApp.Core.Enums;
using EduMethodApp.Core.Interfaces;
using EduMethodApp.Core.Models;
using EduMethodApp.Infrastructure.Data;
using Microsoft.Extensions.Logging;

namespace EduMethodApp.Application.Services;

// ─── Test Service ─────────────────────────────────────────────────────────────

public class TestService : ITestService
{
    private readonly ITopicRepository _topics;
    private readonly ITestResultRepository _results;
    private readonly ILogger<TestService> _logger;

    public TestService(ITopicRepository topics, ITestResultRepository results, ILogger<TestService> logger)
    {
        _topics = topics;
        _results = results;
        _logger = logger;
    }

    public async Task<TestSession> StartSessionAsync(int topicId, int userId, CancellationToken ct = default)
    {
        var topic = await _topics.GetWithQuestionsAsync(topicId, ct)
            ?? throw new InvalidOperationException($"Topic {topicId} not found");

        // Shuffle questions for variety
        var questions = topic.Questions.OrderBy(_ => Random.Shared.Next()).ToList();

        return new TestSession(topicId, userId, questions, DateTime.Now);
    }

    public async Task<TestResult> SubmitAnswersAsync(
        TestSession session,
        IReadOnlyDictionary<int, List<int>> answers,
        CancellationToken ct = default)
    {
        var userAnswers = new List<UserAnswer>();
        int score = 0;
        int maxScore = 0;

        foreach (var question in session.Questions)
        {
            maxScore += question.Points;
            var correctIds = question.Answers.Where(a => a.IsCorrect).Select(a => a.Id).ToHashSet();
            var selectedIds = answers.TryGetValue(question.Id, out var sel) ? sel : new();
            var isCorrect = correctIds.SetEquals(selectedIds);

            if (isCorrect) score += question.Points;

            // Populate Question navigation property so results view can show details
            var ua = new UserAnswer
            {
                QuestionId = question.Id,
                Question = question,   // attach in-memory — no extra DB round-trip
                IsCorrect = isCorrect,
                // Use Selections collection directly — avoids the CSV setter
                // which creates UserAnswerSelection objects without UserAnswerId (FK=0).
                Selections = selectedIds
                    .Select(id => new UserAnswerSelection { AnswerId = id })
                    .ToList()
            };
            userAnswers.Add(ua);
        }

        var duration = (int)(DateTime.Now - session.StartedAt).TotalSeconds;

        var result = new TestResult
        {
            UserId = session.UserId,
            TopicId = session.TopicId,
            Score = score,
            MaxScore = maxScore,
            DurationSeconds = duration,
            CompletedAt = DateTime.Now,
            UserAnswers = userAnswers
        };

        // Link result back so UserAnswer.TestResult is populated in memory
        foreach (var ua in userAnswers) ua.TestResult = result;

        // Save in-memory Question refs for UI result display
        var questionMap = userAnswers.ToDictionary(ua => ua.QuestionId, ua => ua.Question);
        var topicRef = session.Questions.FirstOrDefault()?.Topic ?? null;

        // Detach ALL navigation properties so EF Core does NOT try to INSERT
        // rows that already exist in the DB (Topic, Question, Answer, User, TestResult).
        result.Topic = null!;
        result.User = null!;
        foreach (var ua in userAnswers)
        {
            ua.Question = null!;
            ua.TestResult = null!;  // prevent circular reference when EF tracks ua
            foreach (var sel in ua.Selections)
                sel.Answer = null!;
        }

        await _results.AddAsync(result, ct);

        // Re-attach for in-memory UI display after DB save
        foreach (var ua in result.UserAnswers)
        {
            if (questionMap.TryGetValue(ua.QuestionId, out var q))
                ua.Question = q;
        }
        _logger.LogInformation("Test submitted: User={UserId}, Topic={TopicId}, Score={Score}/{MaxScore}",
            session.UserId, session.TopicId, score, maxScore);

        return result;
    }

    public Task<IReadOnlyList<TestResult>> GetHistoryAsync(int userId, CancellationToken ct = default)
        => _results.GetByUserAsync(userId, ct);
}

// ─── Search Service ───────────────────────────────────────────────────────────

public class SearchService : ISearchService
{
    private readonly ITopicRepository _topics;
    private readonly string _connectionString;

    public SearchService(ITopicRepository topics, string connectionString)
    {
        _topics = topics;
        _connectionString = connectionString;
    }

    public async Task<IReadOnlyList<SearchResult>> SearchAsync(string query, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(query) || query.Length < 2)
            return Array.Empty<SearchResult>();

        // ── Primary: FTS5 (поддерживает кириллицу через индекс) ────────────────
        var ftsIds = await FtsInitializer.SearchAsync(_connectionString, query);

        IReadOnlyList<Topic> topics;
        if (ftsIds.Count > 0)
        {
            // Загружаем топики по найденным id, сохраняем порядок релевантности
            var idSet = ftsIds.ToList();
            var all = await _topics.SearchByIdsAsync(idSet, ct);
            topics = idSet
                .Select(id => all.FirstOrDefault(t => t.Id == id))
                .Where(t => t is not null)
                .ToList()!;
        }
        else
        {
            // ── Fallback: EF Contains (LIKE) для случая, когда FTS ещё не готов ─
            topics = await _topics.SearchAsync(query, ct);
        }

        var lower = query.ToLowerInvariant();
        return topics.Select(t =>
        {
            var snippet = ExtractSnippet(t.Content, lower);
            var relevance = ComputeRelevance(t, lower);
            return new SearchResult(
                t.Id, t.Title,
                t.Section?.Title ?? "",
                t.Section?.Module?.Title ?? "",
                snippet, relevance);
        })
        .OrderByDescending(r => r.Relevance)
        .ToList();
    }

    private static string ExtractSnippet(string content, string query)
    {
        var idx = content.ToLowerInvariant().IndexOf(query, StringComparison.Ordinal);
        if (idx < 0) return content.Length > 150 ? content[..150] + "…" : content;

        var start = Math.Max(0, idx - 60);
        var end = Math.Min(content.Length, idx + query.Length + 90);
        var snippet = content[start..end].Replace('\n', ' ');
        return (start > 0 ? "…" : "") + snippet + (end < content.Length ? "…" : "");
    }

    private static double ComputeRelevance(Topic t, string query)
    {
        double score = 0;
        if (t.Title.ToLowerInvariant().Contains(query)) score += 10;
        var contentCount = CountOccurrences(t.Content.ToLowerInvariant(), query);
        score += Math.Min(contentCount, 5);
        return score;
    }

    private static int CountOccurrences(string source, string value)
    {
        int count = 0, idx = 0;
        while ((idx = source.IndexOf(value, idx, StringComparison.Ordinal)) >= 0)
        { count++; idx += value.Length; }
        return count;
    }
}


