// ─── IReadingProgressService.cs ───────────────────────────────────────────────
// Файл: src/Core/Interfaces/IReadingProgressService.cs

namespace EduMethodApp.Core.Interfaces;

public interface IReadingProgressService
{
    /// <summary>Отметить топик как прочитанный (обновляет timestamp).</summary>
    void MarkRead(int userId, int topicId);

    /// <summary>Прочитан ли топик?</summary>
    bool IsRead(int userId, int topicId);

    /// <summary>Количество прочитанных топиков из переданного списка.</summary>
    int CountRead(int userId, IEnumerable<int> topicIds);

    /// <summary>Процент прочтения: 0–100.</summary>
    double GetModuleProgress(int userId, IEnumerable<int> allTopicIds);

    /// <summary>Все прочитанные topicId для пользователя.</summary>
    IReadOnlySet<int> GetReadTopics(int userId);

    /// <summary>Сбросить прогресс пользователя.</summary>
    void Reset(int userId);

    /// <summary>
    /// Дата/время последнего прочтения топика.
    /// Возвращает null, если тема не была открыта.
    /// </summary>
    DateTime? GetLastReadAt(int userId, int topicId);

    /// <summary>
    /// Возвращает topicId из allTopicIds, которые не открывались более <paramref name="daysAgo"/> дней.
    /// Используется для Spaced Repetition — режима повторения.
    /// </summary>
    IReadOnlyList<int> GetStaleTopics(int userId, IEnumerable<int> allTopicIds, int daysAgo = 7);
}
