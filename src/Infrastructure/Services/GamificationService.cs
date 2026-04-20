// ─── GamificationService.cs ──────────────────────────────────────────────────
// Файл: src/Infrastructure/Services/GamificationService.cs
//
// Ядро геймификации: начисление XP, обновление стрика, выдача достижений.

using EduMethodApp.Core.Interfaces;
using EduMethodApp.Core.Models;

namespace EduMethodApp.Infrastructure.Services;

public class GamificationService : IGamificationService
{
    private readonly IUserXpRepository      _xpRepo;
    private readonly IAchievementRepository _achRepo;
    private readonly IXpEventRepository     _eventRepo;

    // ── XP за каждое событие ─────────────────────────────────────────────────
    private static readonly Dictionary<string, int> XpTable = new()
    {
        ["topic_read"]   = 10,
        ["test_passed"]  = 25,
        ["test_ace"]     = 50,   // >= 90 %
        ["streak_bonus"] =  5,   // ежедневный бонус (сверх streak-достижений)
    };

    // ── Уровни (минимальный XP для входа) ────────────────────────────────────
    private static readonly (int MinXp, string Emoji, string Label)[] Levels =
    [
        (     0, "🌱", "Новичок"),
        (   200, "🌿", "Ученик"),
        (   600, "🌳", "Студент"),
        (  1200, "⚡", "Практикант"),
        (  2500, "🔥", "Знаток"),
        (  5000, "💡", "Специалист"),
        (  9000, "🛡️", "Эксперт"),
        ( 14000, "💎", "Мастер"),
        ( 20000, "👑", "Гуру"),
        ( 30000, "🚀", "Чемпион"),
    ];

    public GamificationService(
        IUserXpRepository      xpRepo,
        IAchievementRepository achRepo,
        IXpEventRepository     eventRepo)
    {
        _xpRepo    = xpRepo;
        _achRepo   = achRepo;
        _eventRepo = eventRepo;
    }

    // ─── IGamificationService ─────────────────────────────────────────────────

    public async Task<GamificationResult> TrackEventAsync(
        int userId,
        string reason,
        string? context = null,
        CancellationToken ct = default)
    {
        var xp    = await GetOrCreateXpAsync(userId, ct);
        var delta = XpTable.GetValueOrDefault(reason, 0);

        // ── Обновить стрик ────────────────────────────────────────────────────
        var today     = DateTime.UtcNow.Date;
        var yesterday = today.AddDays(-1);

        if (xp.LastActivityDate is null || xp.LastActivityDate.Value.Date < yesterday)
        {
            // Пропустил день(и) — сброс
            xp.CurrentStreak = 1;
        }
        else if (xp.LastActivityDate.Value.Date == yesterday)
        {
            // Продолжение стрика
            xp.CurrentStreak++;
            delta += XpTable.GetValueOrDefault("streak_bonus", 0);
        }
        // else — сегодня уже был, стрик не меняем

        xp.LastActivityDate = today;
        xp.MaxStreak        = Math.Max(xp.MaxStreak, xp.CurrentStreak);

        // ── Начислить XP ──────────────────────────────────────────────────────
        xp.TotalXp += delta;
        await _xpRepo.UpsertAsync(xp, ct);

        // ── Залогировать событие ──────────────────────────────────────────────
        if (delta > 0)
        {
            await _eventRepo.AddAsync(new XpEvent
            {
                UserId     = userId,
                Reason     = reason,
                Context    = context,
                Delta      = delta,
                OccurredAt = DateTime.UtcNow,
            }, ct);
        }

        // ── Проверить достижения ──────────────────────────────────────────────
        var newAchievements = await CheckAndGrantAchievementsAsync(userId, reason, xp, ct);

        return new GamificationResult(delta, newAchievements);
    }

    public async Task<UserXp> GetOrCreateXpAsync(int userId, CancellationToken ct = default)
    {
        var xp = await _xpRepo.GetByUserAsync(userId, ct);
        if (xp is not null) return xp;

        var created = new UserXp { UserId = userId };
        return await _xpRepo.UpsertAsync(created, ct);
    }

    public async Task<IReadOnlyList<AchievementStatus>> GetAchievementsAsync(
        int userId, CancellationToken ct = default)
    {
        var defs      = await _achRepo.GetAllDefinitionsAsync(ct);
        var unlocked  = await _achRepo.GetUserAchievementsAsync(userId, ct);
        var unlockedMap = unlocked.ToDictionary(u => u.AchievementDefinitionId);

        return defs.Select(d =>
        {
            var found = unlockedMap.TryGetValue(d.Id, out var ua);
            return new AchievementStatus(
                d.Key, d.Title, d.Description, d.Emoji, d.XpReward,
                IsUnlocked: found,
                UnlockedAt: found ? ua!.UnlockedAt : null);
        }).ToList();
    }

    // ─── Вспомогательные методы ───────────────────────────────────────────────

    private async Task<IReadOnlyList<(string, string, string)>> CheckAndGrantAchievementsAsync(
        int userId, string reason, UserXp xp, CancellationToken ct)
    {
        var granted = new List<(string Emoji, string Title, string Desc)>();

        // Собираем статистику только если нужна (избегаем лишних запросов)
        int? testCount  = null;
        int? aceCount   = null;
        int? topicCount = null;

        async Task<int> Tests()  => testCount  ??= await _eventRepo.CountByReasonAsync(userId, "test_passed", ct)
                                                  + await _eventRepo.CountByReasonAsync(userId, "test_ace",    ct);
        async Task<int> Aces()   => aceCount   ??= await _eventRepo.CountByReasonAsync(userId, "test_ace",    ct);
        async Task<int> Topics() => topicCount ??= await _eventRepo.CountByReasonAsync(userId, "topic_read",  ct);

        // Правила: ключ → условие
        var rules = new (string Key, Func<Task<bool>> Condition)[]
        {
            // Первые шаги
            ("first_test",  async () => reason is "test_passed" or "test_ace"),
            ("first_topic", async () => reason == "topic_read"),
            ("first_ace",   async () => reason == "test_ace"),

            // Прогресс тестов
            ("tests_5",     async () => await Tests() >= 5),
            ("tests_25",    async () => await Tests() >= 25),
            ("tests_100",   async () => await Tests() >= 100),

            // Качество
            ("ace_5",       async () => await Aces() >= 5),
            ("ace_10",      async () => await Aces() >= 10),

            // Чтение
            ("topics_10",   async () => await Topics() >= 10),
            ("topics_50",   async () => await Topics() >= 50),

            // Стрики
            ("streak_3",    async () => xp.CurrentStreak >= 3),
            ("streak_7",    async () => xp.CurrentStreak >= 7),
            ("streak_30",   async () => xp.CurrentStreak >= 30),

            // XP-вехи
            ("xp_500",      async () => xp.TotalXp >= 500),
            ("xp_5000",     async () => xp.TotalXp >= 5000),
            ("xp_20000",    async () => xp.TotalXp >= 20000),
        };

        foreach (var (key, condition) in rules)
        {
            // Быстрая проверка: условие выполнено?
            if (!await condition()) continue;

            // Уже есть?
            if (await _achRepo.HasUserAchievementAsync(userId, key, ct)) continue;

            // Выдаём
            var def = await _achRepo.GetDefinitionByKeyAsync(key, ct);
            if (def is null) continue;

            await _achRepo.GrantAsync(userId, def.Id, ct);

            // Начислить бонусный XP за достижение (если > 0)
            if (def.XpReward > 0)
            {
                xp.TotalXp += def.XpReward;
                await _xpRepo.UpsertAsync(xp, ct);
                await _eventRepo.AddAsync(new XpEvent
                {
                    UserId  = userId, Reason = "achievement",
                    Context = def.Key, Delta = def.XpReward,
                    OccurredAt = DateTime.UtcNow,
                }, ct);
            }

            granted.Add((def.Emoji, def.Title, def.Description));
        }

        return granted;
    }

    // ─── Статические хелперы (используются в GamificationViewModel) ──────────

    public static (int Level, string Emoji, string Label) GetLevel(int totalXp)
    {
        for (var i = Levels.Length - 1; i >= 0; i--)
        {
            if (totalXp >= Levels[i].MinXp)
                return (i + 1, Levels[i].Emoji, Levels[i].Label);
        }
        return (1, Levels[0].Emoji, Levels[0].Label);
    }

    /// <returns>Прогресс внутри текущего уровня [0..1].</returns>
    public static double GetLevelProgress(int totalXp)
    {
        for (var i = Levels.Length - 1; i >= 0; i--)
        {
            if (totalXp < Levels[i].MinXp) continue;
            if (i == Levels.Length - 1) return 1.0;   // макс уровень
            var next = Levels[i + 1].MinXp;
            var cur  = Levels[i].MinXp;
            return (double)(totalXp - cur) / (next - cur);
        }
        return 0;
    }

    public static (int Current, int Next) GetXpThresholds(int totalXp)
    {
        for (var i = Levels.Length - 1; i >= 0; i--)
        {
            if (totalXp < Levels[i].MinXp) continue;
            if (i == Levels.Length - 1) return (Levels[i].MinXp, Levels[i].MinXp);
            return (Levels[i].MinXp, Levels[i + 1].MinXp);
        }
        return (0, Levels[1].MinXp);
    }
}
