// ─── GamificationViewModel.cs ────────────────────────────────────────────────
// Файл: src/Application/ViewModels/GamificationViewModel.cs
//
// Добавить в проект. Привязывается к XP-виджету в сайдбаре и
// вкладке достижений в ProgressView.

using System.Collections.ObjectModel;
using EduMethodApp.Core.Interfaces;
using EduMethodApp.Infrastructure.Services;

namespace EduMethodApp.Application.ViewModels;

public class GamificationViewModel : BaseViewModel
{
    private readonly IGamificationService  _svc;
    private readonly ICurrentUserService   _currentUser;

    // ── Событие для Toast-уведомлений ─────────────────────────────────────────
    /// <summary>
    /// Срабатывает когда пользователь получает новое достижение.
    /// Параметры: (emoji, title, description).
    /// Подписаться в MainWindow.xaml.cs → вызвать ShowGamificationToast(…).
    /// </summary>
    public event Action<string, string, string>? GamificationEventFired;

    // ── Binding-свойства ──────────────────────────────────────────────────────

    private int _totalXp;
    public int TotalXp
    {
        get => _totalXp;
        private set => SetProperty(ref _totalXp, value);
    }

    private int _currentStreak;
    public int CurrentStreak
    {
        get => _currentStreak;
        private set
        {
            if (SetProperty(ref _currentStreak, value))
            {
                OnPropertyChanged(nameof(StreakLabel));
                OnPropertyChanged(nameof(HasStreak));
            }
        }
    }

    private int _level;
    public int Level
    {
        get => _level;
        private set => SetProperty(ref _level, value);
    }

    private string _levelEmoji = "🌱";
    public string LevelEmoji
    {
        get => _levelEmoji;
        private set => SetProperty(ref _levelEmoji, value);
    }

    private string _levelName = "Новичок";
    public string LevelName
    {
        get => _levelName;
        private set => SetProperty(ref _levelName, value);
    }

    private double _levelProgress;
    /// <summary>Прогресс внутри текущего уровня [0..1] для ProgressBar.</summary>
    public double LevelProgress
    {
        get => _levelProgress;
        private set => SetProperty(ref _levelProgress, value);
    }

    private string _xpProgressText = "0 / 200 XP";
    public string XpProgressText
    {
        get => _xpProgressText;
        private set => SetProperty(ref _xpProgressText, value);
    }

    // Составные строки для XAML
    public string LevelLabel  => $"Ур. {Level} · {LevelName}";
    public string StreakLabel  => CurrentStreak > 0 ? $"🔥 Стрик: {CurrentStreak} дн." : "Начни серию!";
    public bool   HasStreak    => CurrentStreak > 0;

    // ── Достижения ────────────────────────────────────────────────────────────

    public ObservableCollection<AchievementItemVm> Achievements { get; } = new();

    private int _unlockedCount;
    public int UnlockedCount
    {
        get => _unlockedCount;
        private set => SetProperty(ref _unlockedCount, value);
    }

    public int TotalCount => Achievements.Count;

    // ── Конструктор ───────────────────────────────────────────────────────────

    public GamificationViewModel(IGamificationService svc, ICurrentUserService currentUser)
    {
        _svc         = svc;
        _currentUser = currentUser;
    }

    // ─── Публичные методы ─────────────────────────────────────────────────────

    /// <summary>
    /// Загрузить/обновить данные из БД.
    /// Вызывать при старте приложения и после TrackEventAsync.
    /// </summary>
    public async Task RefreshAsync(CancellationToken ct = default)
    {
        var userId = _currentUser.CurrentUserId;
        var xp     = await _svc.GetOrCreateXpAsync(userId, ct);
        ApplyXp(xp.TotalXp, xp.CurrentStreak);

        var statuses = await _svc.GetAchievementsAsync(userId, ct);
        Achievements.Clear();
        foreach (var s in statuses)
            Achievements.Add(new AchievementItemVm(s));

        UnlockedCount = Achievements.Count(a => a.IsUnlocked);
        OnPropertyChanged(nameof(TotalCount));
    }

    /// <summary>
    /// Зарегистрировать событие и обновить UI.
    /// Вызывать из TestViewModel (после сдачи теста) и TopicViewModel (после чтения темы).
    /// </summary>
    public async Task TrackEventAsync(string reason, string? context = null, CancellationToken ct = default)
    {
        var userId = _currentUser.CurrentUserId;
        var result = await _svc.TrackEventAsync(userId, reason, context, ct);

        // Обновляем XP в UI
        var xp = await _svc.GetOrCreateXpAsync(userId, ct);
        ApplyXp(xp.TotalXp, xp.CurrentStreak);

        // Уведомления о новых достижениях
        foreach (var (emoji, title, desc) in result.NewAchievements)
        {
            GamificationEventFired?.Invoke(emoji, title, desc);

            // Обновить конкретный элемент в коллекции
            var item = Achievements.FirstOrDefault(a => a.Title == title);
            if (item is not null)
            {
                item.IsUnlocked  = true;
                item.UnlockedAt  = DateTime.Now;
            }
        }

        if (result.NewAchievements.Count > 0)
        {
            UnlockedCount = Achievements.Count(a => a.IsUnlocked);
        }
    }

    // ── Внутренние хелперы ────────────────────────────────────────────────────

    private void ApplyXp(int totalXp, int streak)
    {
        TotalXp       = totalXp;
        CurrentStreak = streak;

        var (lvl, emoji, label) = GamificationService.GetLevel(totalXp);
        Level       = lvl;
        LevelEmoji  = emoji;
        LevelName   = label;
        LevelProgress = GamificationService.GetLevelProgress(totalXp);

        var (cur, next) = GamificationService.GetXpThresholds(totalXp);
        XpProgressText = next > cur
            ? $"{totalXp - cur} / {next - cur} XP до следующего уровня"
            : "Максимальный уровень!";

        OnPropertyChanged(nameof(LevelLabel));
        OnPropertyChanged(nameof(StreakLabel));
    }
}

// ─── Элемент списка достижений ────────────────────────────────────────────────

public class AchievementItemVm : BaseViewModel
{
    public string Key         { get; }
    public string Emoji       { get; }
    public string Title       { get; }
    public string Description { get; }
    public int    XpReward    { get; }

    private bool _isUnlocked;
    public bool IsUnlocked
    {
        get => _isUnlocked;
        set
        {
            if (SetProperty(ref _isUnlocked, value))
                OnPropertyChanged(nameof(UnlockedLabel));
        }
    }

    private DateTime? _unlockedAt;
    public DateTime? UnlockedAt
    {
        get => _unlockedAt;
        set
        {
            if (SetProperty(ref _unlockedAt, value))
                OnPropertyChanged(nameof(UnlockedLabel));
        }
    }

    public string UnlockedLabel => IsUnlocked
        ? (UnlockedAt.HasValue ? UnlockedAt.Value.ToString("dd.MM.yyyy") : "✓")
        : $"+{XpReward} XP";

    public AchievementItemVm(AchievementStatus s)
    {
        Key         = s.Key;
        Emoji       = s.Emoji;
        Title       = s.Title;
        Description = s.Description;
        XpReward    = s.XpReward;
        _isUnlocked = s.IsUnlocked;
        _unlockedAt = s.UnlockedAt?.ToLocalTime();
    }
}
