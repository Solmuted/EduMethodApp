// ─── ViewModelExtensions.cs ───────────────────────────────────────────────────
// Файл: src/Application/ViewModels/ViewModelExtensions.cs
// Изменения v5: добавлены NavigateBookmarksCommand + SetNavigationHandlers перегрузка.

using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;
using EduMethodApp.Core.Models;

namespace EduMethodApp.Application.ViewModels;

// ── MainViewModel extras ──────────────────────────────────────────────────────
public partial class MainViewModel
{
    private Func<Task>? _navigateHomeHandler;
    private Func<Task>? _navigateModulesHandler;
    private Func<Task>? _navigateAiHandler;
    private Func<Task>? _navigateHistoryHandler;
    private Func<Task>? _navigateConspectusHandler;
    private Func<Task>? _navigateTestsHandler;
    private Func<Task>? _navigateProgressHandler;
    private Func<Task>? _navigateBookmarksHandler;      // NEW

    private IAsyncCommand? _navigateHomeCommand;
    private IAsyncCommand? _navigateModulesCommand;
    private IAsyncCommand? _navigateAiCommand;
    private IAsyncCommand? _navigateHistoryCommand;
    private IAsyncCommand? _navigateConspectusCommand;
    private IAsyncCommand? _navigateTestsCommand;
    private IAsyncCommand? _navigateProgressCommand;
    private IAsyncCommand? _navigateBookmarksCommand;   // NEW

    public IAsyncCommand NavigateHomeCommand =>
        _navigateHomeCommand ??= new AsyncRelayCommand(
            () => _navigateHomeHandler?.Invoke() ?? Task.CompletedTask);

    public IAsyncCommand NavigateModulesCommand =>
        _navigateModulesCommand ??= new AsyncRelayCommand(
            () => _navigateModulesHandler?.Invoke() ?? Task.CompletedTask);

    public IAsyncCommand NavigateAiCommand =>
        _navigateAiCommand ??= new AsyncRelayCommand(
            () => _navigateAiHandler?.Invoke() ?? Task.CompletedTask);

    public IAsyncCommand NavigateHistoryCommand =>
        _navigateHistoryCommand ??= new AsyncRelayCommand(
            () => _navigateHistoryHandler?.Invoke() ?? Task.CompletedTask);

    public IAsyncCommand NavigateConspectusCommand =>
        _navigateConspectusCommand ??= new AsyncRelayCommand(
            () => _navigateConspectusHandler?.Invoke() ?? Task.CompletedTask);

    public IAsyncCommand NavigateTestsCommand =>
        _navigateTestsCommand ??= new AsyncRelayCommand(
            () => _navigateTestsHandler?.Invoke() ?? Task.CompletedTask);

    public IAsyncCommand NavigateProgressCommand =>
        _navigateProgressCommand ??= new AsyncRelayCommand(
            () => _navigateProgressHandler?.Invoke() ?? Task.CompletedTask);

    /// <summary>NEW: переход на экран «Закладки и повторение».</summary>
    public IAsyncCommand NavigateBookmarksCommand =>
        _navigateBookmarksCommand ??= new AsyncRelayCommand(
            () => _navigateBookmarksHandler?.Invoke() ?? Task.CompletedTask);

    public void SetNavigationHandlers(
        Func<Task>  home,
        Func<Task>  modules,
        Func<Task>  ai,
        Func<Task>  history,
        Func<Task>? conspectus = null,
        Func<Task>? tests      = null,
        Func<Task>? progress   = null,
        Func<Task>? bookmarks  = null)  // NEW param
    {
        _navigateHomeHandler       = home;
        _navigateModulesHandler    = modules;
        _navigateAiHandler         = ai;
        _navigateHistoryHandler    = history;
        _navigateConspectusHandler = conspectus;
        _navigateTestsHandler      = tests;
        _navigateProgressHandler   = progress;
        _navigateBookmarksHandler  = bookmarks;  // NEW
    }

    // ── Активная вкладка ──────────────────────────────────────────────────────
    private string _activeTab = "Home";
    public string ActiveTab
    {
        get => _activeTab;
        set
        {
            if (SetProperty(ref _activeTab, value))
                RefreshBreadcrumbsForTab(value);
        }
    }

    // ── Breadcrumbs ───────────────────────────────────────────────────────────
    public ObservableCollection<BreadcrumbItem> Breadcrumbs { get; } = new();

    private static readonly Dictionary<string, string> _tabLabels = new()
    {
        ["Home"]       = "Главная",
        ["Modules"]    = "Учебные модули",
        ["Ai"]         = "ИИ-ассистент",
        ["History"]    = "История тестов",
        ["Conspectus"] = "Конспекты",
        ["Tests"]      = "Тесты",
        ["Progress"]   = "Прогресс",
        ["Bookmarks"]  = "Закладки",
    };

    public void RefreshBreadcrumbsForTab(string tab)
    {
        Breadcrumbs.Clear();
        if (_tabLabels.TryGetValue(tab, out var label))
            Breadcrumbs.Add(new BreadcrumbItem(label, null));
    }

    public void PushBreadcrumb(string title, object? data = null)
    {
        // Replace last if it already has data, or append
        Breadcrumbs.Add(new BreadcrumbItem(title, data));
    }

    // ── Фокус-режим (F11 — скрыть сайдбар) ──────────────────────────────────
    private bool _isFocusMode;
    public bool IsFocusMode
    {
        get => _isFocusMode;
        set => SetProperty(ref _isFocusMode, value);
    }

    private RelayCommand? _toggleFocusModeCmd;
    public RelayCommand ToggleFocusModeCommand =>
        _toggleFocusModeCmd ??= new RelayCommand(() => IsFocusMode = !IsFocusMode);

    // ── Счётчик непрочитанных тем ─────────────────────────────────────────────
    private int _unreadTopicsCount;
    public int UnreadTopicsCount
    {
        get => _unreadTopicsCount;
        set
        {
            if (SetProperty(ref _unreadTopicsCount, value))
            {
                OnPropertyChanged(nameof(HasUnreadTopics));
                OnPropertyChanged(nameof(UnreadTopicsBadge));
            }
        }
    }

    public bool   HasUnreadTopics  => _unreadTopicsCount > 0;
    public string UnreadTopicsBadge => _unreadTopicsCount > 99 ? "99+" : _unreadTopicsCount.ToString();
}

// ── ModulesViewModel extras ───────────────────────────────────────────────────
public partial class ModulesViewModel
{
    public ICommand? SelectModuleCommand   { get; set; }
    public ICommand? SelectSectionCommand  { get; set; }
    public ICommand? StartTestCommand      { get; set; }
    public ICommand? OpenConspectusCommand { get; set; }
    public bool IsEmpty => Modules.Count == 0 && !IsBusy;
}

// ── TopicViewModel extras ─────────────────────────────────────────────────────
public partial class TopicViewModel
{
    public bool HasQuestions  => Topic?.Questions?.Count > 0;
    public int  QuestionCount => Topic?.Questions?.Count ?? 0;
}

// ── QuestionViewModel extras ──────────────────────────────────────────────────
public partial class QuestionViewModel
{
    public bool HasAnswer => SelectedAnswerIds.Count > 0;
}

// ── UserAnswer display helper ─────────────────────────────────────────────────
public static class UserAnswerExtensions
{
    public static string CorrectAnswersText(this UserAnswer ua)
        => ua.Question?.Answers == null
            ? ""
            : string.Join(", ", ua.Question.Answers
                .Where(a => a.IsCorrect)
                .Select(a => a.Text));
}

// ── AiTutorViewModel extras ───────────────────────────────────────────────────
public partial class AiTutorViewModel
{
    public ICommand?             QuickPromptCommand  { get; set; }
    public RelayCommand<string>? OpenModeCommand     { get; set; }
    public AsyncRelayCommand?    RunModeCommand      { get; set; }
    public RelayCommand?         CancelModeCommand   { get; set; }
}

// ── HistoryViewModel extras ───────────────────────────────────────────────────
public partial class HistoryViewModel
{
    private int    _totalAttempts;
    private double _averageScore;
    private int    _passedCount;
    private double _bestScore;
    private int    _currentStreak;

    public int    TotalAttempts { get => _totalAttempts;  set => SetProperty(ref _totalAttempts,  value); }
    public double AverageScore  { get => _averageScore;   set => SetProperty(ref _averageScore,   value); }
    public int    PassedCount   { get => _passedCount;    set => SetProperty(ref _passedCount,    value); }
    public double BestScore     { get => _bestScore;      set => SetProperty(ref _bestScore,      value); }
    public int    CurrentStreak { get => _currentStreak;  set => SetProperty(ref _currentStreak,  value); }

    public bool HasResults      => Results.Count > 0;
    public bool IsEmpty         => Results.Count == 0 && !IsBusy;
    public bool HasExportStatus => !string.IsNullOrEmpty(ExportStatus);

    private string _filter = "All";
    public string Filter
    {
        get => _filter;
        set
        {
            if (SetProperty(ref _filter, value))
            {
                OnPropertyChanged(nameof(FilteredResults));
                OnPropertyChanged(nameof(IsFilterAll));
                OnPropertyChanged(nameof(IsFilterPassed));
                OnPropertyChanged(nameof(IsFilterFailed));
            }
        }
    }

    public bool IsFilterAll    => _filter == "All";
    public bool IsFilterPassed => _filter == "Passed";
    public bool IsFilterFailed => _filter == "Failed";

    public IEnumerable<TestResult> FilteredResults
    {
        get
        {
            IEnumerable<TestResult> q = _filter switch
            {
                "Passed" => Results.Where(r => r.IsPassed),
                "Failed" => Results.Where(r => !r.IsPassed),
                _        => Results
            };

            if (DateFrom.HasValue)
                q = q.Where(r => r.CompletedAt.Date >= DateFrom.Value.Date);

            if (DateTo.HasValue)
                q = q.Where(r => r.CompletedAt.Date <= DateTo.Value.Date);

            if (!string.IsNullOrEmpty(ModuleFilter) && ModuleFilter != "Все модули")
                q = q.Where(r => (r.Topic?.Section?.Module?.Title ?? "") == ModuleFilter);

            return q;
        }
    }

    public RelayCommand FilterAllCommand    => new(() => Filter = "All");
    public RelayCommand FilterPassedCommand => new(() => Filter = "Passed");
    public RelayCommand FilterFailedCommand => new(() => Filter = "Failed");

    public Func<bool>? ConfirmClearRequested { get; set; }
    public Func<int, Task>? NavigateToTestHandler { get; set; }

    // ── Date + Module filters ─────────────────────────────────────────────────

    private DateTime? _dateFrom;
    public DateTime? DateFrom
    {
        get => _dateFrom;
        set
        {
            if (SetProperty(ref _dateFrom, value))
                OnPropertyChanged(nameof(FilteredResults));
        }
    }

    private DateTime? _dateTo;
    public DateTime? DateTo
    {
        get => _dateTo;
        set
        {
            if (SetProperty(ref _dateTo, value))
                OnPropertyChanged(nameof(FilteredResults));
        }
    }

    private string? _moduleFilter; // null = все модули
    public string? ModuleFilter
    {
        get => _moduleFilter;
        set
        {
            if (SetProperty(ref _moduleFilter, value))
                OnPropertyChanged(nameof(FilteredResults));
        }
    }

    /// <summary>Уникальные названия модулей из загруженных результатов (для ComboBox).</summary>
    public IEnumerable<string> AvailableModules =>
        Results
            .Select(r => r.Topic?.Section?.Module?.Title ?? "")
            .Where(m => !string.IsNullOrEmpty(m))
            .Distinct()
            .OrderBy(m => m)
            .Prepend("Все модули");

    public RelayCommand ClearDateFilterCommand => new(() =>
    {
        DateFrom = null;
        DateTo   = null;
    });

    public RelayCommand<TestResult> RetakeTestCommand =>
        new(r =>
        {
            if (r is null) return;
            NavigateToTestHandler?.Invoke(r.TopicId);
        });

    public void RefreshStats()
    {
        TotalAttempts = Results.Count;
        AverageScore  = Results.Count > 0 ? Results.Average(r => r.Percentage) : 0;
        PassedCount   = Results.Count(r => r.IsPassed);
        BestScore     = Results.Count > 0 ? Results.Max(r => r.Percentage) : 0;

        int streak = 0;
        foreach (var r in Results)
        {
            if (r.IsPassed) streak++;
            else break;
        }
        CurrentStreak = streak;

        OnPropertyChanged(nameof(HasResults));
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(FilteredResults));
        OnPropertyChanged(nameof(AvailableModules));
        ExportWordCommand.RaiseCanExecuteChanged();
        ExportExcelCommand.RaiseCanExecuteChanged();
        ExportPdfCommand.RaiseCanExecuteChanged();
        ClearHistoryCommand.RaiseCanExecuteChanged();
    }
}
