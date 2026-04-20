// ─── IGamificationService.cs ─────────────────────────────────────────────────
// Файл: src/Core/Interfaces/IGamificationService.cs
//
// Добавить в проект. Существующий IServices.cs не трогать.

using EduMethodApp.Core.Models;

namespace EduMethodApp.Core.Interfaces;

// ─── Репозитории ─────────────────────────────────────────────────────────────

public interface IUserXpRepository
{
    Task<UserXp?> GetByUserAsync(int userId, CancellationToken ct = default);
    Task<UserXp> UpsertAsync(UserXp entity, CancellationToken ct = default);
}

public interface IAchievementRepository
{
    Task<IReadOnlyList<AchievementDefinition>> GetAllDefinitionsAsync(CancellationToken ct = default);
    Task<AchievementDefinition?> GetDefinitionByKeyAsync(string key, CancellationToken ct = default);
    Task<IReadOnlyList<UserAchievement>> GetUserAchievementsAsync(int userId, CancellationToken ct = default);
    Task<bool> HasUserAchievementAsync(int userId, string key, CancellationToken ct = default);
    Task<UserAchievement> GrantAsync(int userId, int definitionId, CancellationToken ct = default);
}

public interface IXpEventRepository
{
    Task AddAsync(XpEvent xpEvent, CancellationToken ct = default);
    Task<int> CountByReasonAsync(int userId, string reason, CancellationToken ct = default);
}

// ─── Сервис геймификации ──────────────────────────────────────────────────────

/// <summary>
/// Результат одной операции TrackEvent: список новых достижений + начисленный XP.
/// </summary>
public record GamificationResult(
    int XpAwarded,
    IReadOnlyList<(string Emoji, string Title, string Description)> NewAchievements
);

public interface IGamificationService
{
    /// <summary>
    /// Зарегистрировать событие и вернуть все новые награды.
    /// </summary>
    /// <param name="userId">ID пользователя.</param>
    /// <param name="reason">Строковый код события: "test_passed", "test_ace", "topic_read".</param>
    /// <param name="context">Опциональный контекст (название темы).</param>
    Task<GamificationResult> TrackEventAsync(
        int userId,
        string reason,
        string? context = null,
        CancellationToken ct = default);

    /// <summary>Получить текущий XP, уровень и стрик пользователя.</summary>
    Task<UserXp> GetOrCreateXpAsync(int userId, CancellationToken ct = default);

    /// <summary>Список всех достижений с флагом «разблокировано».</summary>
    Task<IReadOnlyList<AchievementStatus>> GetAchievementsAsync(int userId, CancellationToken ct = default);
}

/// <summary>Достижение + статус (разблокировано или нет).</summary>
public record AchievementStatus(
    string Key,
    string Title,
    string Description,
    string Emoji,
    int XpReward,
    bool IsUnlocked,
    DateTime? UnlockedAt
);
