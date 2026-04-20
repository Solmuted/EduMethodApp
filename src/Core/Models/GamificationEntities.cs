// ─── GamificationEntities.cs ─────────────────────────────────────────────────
// Файл: src/Core/Models/GamificationEntities.cs
//
// Добавить в проект. Существующий Entities.cs не трогать.

namespace EduMethodApp.Core.Models;

// ─── XP / Уровни ─────────────────────────────────────────────────────────────

/// <summary>
/// Накопленный XP и текущий стрик для пользователя.
/// Одна запись на пользователя (создаётся при первом событии).
/// </summary>
public class UserXp
{
    public int Id              { get; set; }
    public int UserId          { get; set; }
    public User User           { get; set; } = null!;

    /// <summary>Суммарный накопленный XP.</summary>
    public int TotalXp         { get; set; }

    /// <summary>Текущий стрик (дней подряд с активностью).</summary>
    public int CurrentStreak   { get; set; }

    /// <summary>Максимальный стрик за всё время.</summary>
    public int MaxStreak       { get; set; }

    /// <summary>Дата последней активности (только дата, без времени).</summary>
    public DateTime? LastActivityDate { get; set; }
}

// ─── Определение достижений ───────────────────────────────────────────────────

/// <summary>
/// Шаблон достижения (статичные данные, заполняются при сиде).
/// </summary>
public class AchievementDefinition
{
    public int    Id          { get; set; }
    /// <summary>Уникальный строковый ключ, напр. "first_test", "streak_7".</summary>
    public string Key         { get; set; } = string.Empty;
    public string Title       { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    /// <summary>Эмодзи-иконка для UI, напр. "🎯".</summary>
    public string Emoji       { get; set; } = "🏅";
    /// <summary>XP, начисляемые за получение этого достижения.</summary>
    public int    XpReward    { get; set; }

    public ICollection<UserAchievement> UserAchievements { get; set; } = new List<UserAchievement>();
}

/// <summary>
/// Выданное пользователю достижение (факт разблокировки).
/// </summary>
public class UserAchievement
{
    public int Id                     { get; set; }
    public int UserId                 { get; set; }
    public User User                  { get; set; } = null!;

    public int AchievementDefinitionId { get; set; }
    public AchievementDefinition Definition { get; set; } = null!;

    public DateTime UnlockedAt        { get; set; } = DateTime.UtcNow;
}

// ─── Журнал XP-событий ───────────────────────────────────────────────────────

/// <summary>
/// Запись о каждом начислении XP — для аудита и будущей аналитики.
/// </summary>
public class XpEvent
{
    public int    Id          { get; set; }
    public int    UserId      { get; set; }
    public User   User        { get; set; } = null!;

    /// <summary>Тип события: "test_passed", "test_ace", "topic_read", "streak_bonus", "achievement".</summary>
    public string Reason      { get; set; } = string.Empty;
    /// <summary>Опциональный контекст (название темы, ключ достижения и т.п.).</summary>
    public string? Context    { get; set; }
    public int    Delta       { get; set; }
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
}
