// ─── ViewModelExtensions_Progress.cs ─────────────────────────────────────────
// Файл: src/Application/ViewModels/ViewModelExtensions_Progress.cs
//
// Расширяет TopicViewModel и HomeViewModel поддержкой прогресса чтения.
// Добавить этот файл в проект; существующие файлы менять не нужно.

using System.Collections.ObjectModel;
using EduMethodApp.Core.Interfaces;
using EduMethodApp.Core.Models;

namespace EduMethodApp.Application.ViewModels;

// ── TopicViewModel — авто-отметка «прочитано» при открытии ───────────────────

public partial class TopicViewModel
{
    // Инжектируется через конструктор TopicViewModel
    private IReadingProgressService? _progress;
    private ICurrentUserService? _currentUserForProgress;
    private GamificationViewModel? _gamVm;

    /// <summary>Инжектируется из DI-фабрики (ServiceRegistration).</summary>
    public void SetGamification(GamificationViewModel gam) => _gamVm = gam;

    /// <summary>
    /// Полная инициализация с ICurrentUserService (вызывается из DI-фабрики).
    /// </summary>
    public void SetProgressService(IReadingProgressService svc, ICurrentUserService currentUser)
    {
        _progress               = svc;
        _currentUserForProgress = currentUser;
    }

    /// <summary>
    /// Упрощённая инициализация без ICurrentUserService (обратная совместимость
    /// с MainWindow code-behind, который не имеет доступа к ICurrentUserService).
    /// В этом случае для прогресса используется CurrentUserId = 1.
    /// </summary>
    public void SetProgressService(IReadingProgressService svc)
    {
        _progress = svc;
        // _currentUserForProgress остаётся null → IsRead/OnTopicLoaded используют fallback 1
    }

    /// <summary>True если топик уже был открыт ранее.</summary>
    public bool IsRead
    {
        get
        {
            var uid = _currentUserForProgress?.CurrentUserId ?? 1;
            return _progress?.IsRead(uid, _topicId) ?? false;
        }
    }

    /// <summary>Вызывается из LoadAsync после успешной загрузки.</summary>
    internal void OnTopicLoaded()
    {
        if (_progress is null || _topicId <= 0) return;
        var uid = _currentUserForProgress?.CurrentUserId ?? 1;
        _progress.MarkRead(uid, _topicId);
        OnPropertyChanged(nameof(IsRead));

        // ── Геймификация ────────────────────────────────────────────────────────
        if (_gamVm is not null)
            _ = _gamVm.TrackEventAsync("topic_read", Topic?.Title);
    }
}

// ── ModuleProgressItem — для отображения прогресса модуля на главной ──────────

public record ModuleProgressItem(
    Module Module,
    int ReadCount,
    int TotalCount,
    double Percentage)
{
    public string ProgressText => $"{ReadCount} / {TotalCount}";
    public string PercentText  => $"{Percentage:F0}%";
}

// ── HomeViewModel — расширение: прогресс по модулям ──────────────────────────

public partial class HomeViewModel
{
    private IReadingProgressService? _progress;

    public ObservableCollection<ModuleProgressItem> ModuleProgress { get; } = new();

    private int _topicsRead;
    public int TopicsRead
    {
        get => _topicsRead;
        set => SetProperty(ref _topicsRead, value);
    }

    private double _overallProgress;
    /// <summary>Общий процент прочитанных топиков, 0–100.</summary>
    public double OverallProgress
    {
        get => _overallProgress;
        set => SetProperty(ref _overallProgress, value);
    }

    private int _unreadCount;
    /// <summary>Количество тем, которые пользователь ещё не открывал.</summary>
    public int UnreadCount
    {
        get => _unreadCount;
        set => SetProperty(ref _unreadCount, value);
    }

    public void SetProgressService(IReadingProgressService svc)
    {
        _progress = svc;
    }

    /// <summary>
    /// Вызывать после LoadAsync (или при возврате на главную) —
    /// обновляет статистику прогресса чтения.
    /// </summary>
    public void RefreshReadingProgress(IReadOnlyList<Module> allModules)
    {
        if (_progress is null) return;

        const int uid = 1;

        ModuleProgress.Clear();

        int totalRead  = 0;
        int totalCount = 0;

        foreach (var m in allModules)
        {
            var topicIds = m.Sections
                .SelectMany(s => s.Topics)
                .Select(t => t.Id)
                .ToList();

            var readCount = _progress.CountRead(uid, topicIds);
            var pct = topicIds.Count > 0
                ? (double)readCount / topicIds.Count * 100.0
                : 0;

            ModuleProgress.Add(new ModuleProgressItem(m, readCount, topicIds.Count, pct));
            totalRead  += readCount;
            totalCount += topicIds.Count;
        }

        TopicsRead      = totalRead;
        OverallProgress = totalCount > 0 ? (double)totalRead / totalCount * 100.0 : 0;
        UnreadCount     = totalCount - totalRead;

        OnPropertyChanged(nameof(TopicsRead));
        OnPropertyChanged(nameof(OverallProgress));
        OnPropertyChanged(nameof(UnreadCount));
    }
}
