// ─── ProgressViewModel.cs ────────────────────────────────────────────────────
// Файл: src/Application/ViewModels/ProgressViewModel.cs

using System.Collections.ObjectModel;
using EduMethodApp.Core.Interfaces;
using EduMethodApp.Core.Models;

namespace EduMethodApp.Application.ViewModels;

// ── Вспомогательные модели ────────────────────────────────────────────────────

public record ModuleProgressRow(
    string Title,
    int    ReadCount,
    int    TotalCount,
    double Percentage);

public record ActivityDay(
    DateTime Date,
    int      Count)
{
    public string Label   => Date.ToString("dd.MM");
    public string DayName => Date.ToString("ddd", new System.Globalization.CultureInfo("ru-RU"));
}

public record AchievementBadge(
    string Emoji,
    string Title,
    string Description,
    bool   Unlocked);

public record TestStatRow(
    string TopicTitle,
    double BestPercent,
    int    Attempts,
    DateTime LastAt)
{
    public string BestText => $"{BestPercent:F0}%";
    public string AttemptsText => Attempts == 1 ? "1 попытка" : $"{Attempts} попытки";
    public string LastAtText => LastAt.ToString("dd.MM.yyyy");
    public string Grade => BestPercent switch { >= 90 => "A", >= 75 => "B", >= 60 => "C", _ => "F" };
    public string GradeBrush => BestPercent switch
    {
        >= 90 => "#22C55E",
        >= 75 => "#3B82F6",
        >= 60 => "#F59E0B",
        _     => "#EF4444"
    };
}


public record ScorePoint(
    int      Index,
    double   Percent,
    string   TopicTitle,
    DateTime Date)
{
    public string Label    => $"{Index}";
    public string Tooltip  => $"{TopicTitle}\n{Date:dd.MM.yyyy} — {Percent:F0}%";
    public string PercentText => $"{Percent:F0}%";
}

public record WeakTopic(
    string TopicTitle,
    string ModuleTitle,
    double AvgPercent,
    int    Attempts)
{
    public string AvgText    => $"{AvgPercent:F0}%";
    public string GradeBrush => AvgPercent switch { >= 60 => "#F59E0B", _ => "#EF4444" };
}

public record HeatCell(
    DateTime Date,
    int      Count)
{
    public string Tooltip => Count == 0
        ? Date.ToString("dd.MM.yyyy")
        : $"{Date:dd.MM.yyyy}: {Count} действий";
    // 0=none 1=low 2=mid 3=high
    public int Level => Count switch { 0 => 0, <= 2 => 1, <= 5 => 2, _ => 3 };
}

// ── ViewModel ─────────────────────────────────────────────────────────────────

public partial class ProgressViewModel : BaseViewModel
{
    private readonly IReadingProgressService  _readingProgress;
    private readonly ITestResultRepository    _testResults;
    private readonly IModuleRepository        _modules;
    private readonly ICurrentUserService      _currentUser;
    private GamificationViewModel?            _gamification;

    /// <summary>
    /// Инжектировать GamificationViewModel — единственный источник правды
    /// для достижений. Вызывается из ServiceRegistration после создания VM.
    /// </summary>
    public void SetGamification(GamificationViewModel gamification)
        => _gamification = gamification;

    // ── Команды ───────────────────────────────────────────────────────────────
    public AsyncRelayCommand LoadCommand { get; }

    // ── Общая статистика ──────────────────────────────────────────────────────
    private int _topicsRead;
    public int TopicsRead { get => _topicsRead; private set => SetProperty(ref _topicsRead, value); }

    private int _topicsTotal;
    public int TopicsTotal { get => _topicsTotal; private set => SetProperty(ref _topicsTotal, value); }

    private double _readingPercent;
    public double ReadingPercent { get => _readingPercent; private set => SetProperty(ref _readingPercent, value); }

    private int _testsPassed;
    public int TestsPassed { get => _testsPassed; private set => SetProperty(ref _testsPassed, value); }

    private int _testsTotal;
    public int TestsTotal { get => _testsTotal; private set => SetProperty(ref _testsTotal, value); }

    private double _avgScore;
    public double AvgScore { get => _avgScore; private set => SetProperty(ref _avgScore, value); }
    public string AvgScoreText => $"{AvgScore:F0}%";

    private int _studyDaysStreak;
    public int StudyDaysStreak { get => _studyDaysStreak; private set => SetProperty(ref _studyDaysStreak, value); }

    private int _totalStudyMinutes;
    public int TotalStudyMinutes { get => _totalStudyMinutes; private set => SetProperty(ref _totalStudyMinutes, value); }
    public string TotalStudyText => TotalStudyMinutes >= 60
        ? $"{TotalStudyMinutes / 60} ч {TotalStudyMinutes % 60} мин"
        : $"{TotalStudyMinutes} мин";

    // ── Прогресс по модулям ───────────────────────────────────────────────────
    public ObservableCollection<ModuleProgressRow> ModuleRows { get; } = new();

    // ── График активности (последние 14 дней) ──────────────────────────────────
    public ObservableCollection<ActivityDay> ActivityDays { get; } = new();
    private int _maxActivity = 1;
    public int MaxActivity { get => _maxActivity; private set => SetProperty(ref _maxActivity, value); }

    // ── Достижения ────────────────────────────────────────────────────────────
    // Данные берутся из GamificationViewModel (единственный источник правды).
    // Если GamificationViewModel не передан — коллекция остаётся пустой.
    public ObservableCollection<AchievementBadge> Badges { get; } = new();

    // ── Статистика тестов по темам ────────────────────────────────────────────
    public ObservableCollection<TestStatRow> TestStats { get; } = new();

    // ── График баллов (последние 20 тестов) ──────────────────────────────────────
    public ObservableCollection<ScorePoint> ScoreHistory { get; } = new();
    private double _scoreChartMax = 100;
    public double ScoreChartMax { get => _scoreChartMax; private set => SetProperty(ref _scoreChartMax, value); }

    // ── Слабые темы (средний балл < 70%) ─────────────────────────────────────
    public ObservableCollection<WeakTopic> WeakTopics { get; } = new();
    private bool _hasWeakTopics;
    public bool HasWeakTopics { get => _hasWeakTopics; private set => SetProperty(ref _hasWeakTopics, value); }

    // ── Тепловая карта (91 день = 13 недель) ─────────────────────────────────
    public ObservableCollection<HeatCell> HeatCells { get; } = new();
    // Weeks: list of 7-day columns for the grid
    public ObservableCollection<ObservableCollection<HeatCell>> HeatWeeks { get; } = new();

    // ── Среднее время на тест ─────────────────────────────────────────────────
    private double _avgTestMinutes;
    public double AvgTestMinutes { get => _avgTestMinutes; private set => SetProperty(ref _avgTestMinutes, value); }
    private string _avgTimeComparison = "";
    public string AvgTimeComparison { get => _avgTimeComparison; private set => SetProperty(ref _avgTimeComparison, value); }
    public string AvgTestTimeText => AvgTestMinutes < 1
        ? $"{(int)(AvgTestMinutes * 60)} сек"
        : $"{AvgTestMinutes:F1} мин";

    // ── Пустые состояния ──────────────────────────────────────────────────────
    private bool _hasAnyData;
    public bool HasAnyData { get => _hasAnyData; private set => SetProperty(ref _hasAnyData, value); }

    public ProgressViewModel(
        IReadingProgressService readingProgress,
        ITestResultRepository   testResults,
        IModuleRepository       modules,
        ICurrentUserService     currentUser)
    {
        _readingProgress = readingProgress;
        _testResults     = testResults;
        _modules         = modules;
        _currentUser     = currentUser;

        LoadCommand = new AsyncRelayCommand(LoadAsync);
    }

    private async Task LoadAsync()
    {
        IsBusy = true;
        try
        {
            var uid      = _currentUser.CurrentUserId;
            var modules  = await _modules.GetAllAsync();
            var results  = await _testResults.GetByUserAsync(uid);
            var readSet  = _readingProgress.GetReadTopics(uid);

            BuildReadingStats(modules, readSet);
            BuildTestStats(results);
            BuildActivity(results, readSet, modules);
            await BuildBadgesAsync();
            BuildScoreHistory(results);
            BuildWeakTopics(results, modules);
            BuildHeatMap(results);
            BuildAvgTime(results, modules);

            HasAnyData = TopicsRead > 0 || results.Count > 0;
        }
        finally { IsBusy = false; }
    }

    // ── Прогресс чтения ───────────────────────────────────────────────────────

    private void BuildReadingStats(IReadOnlyList<Module> modules, IReadOnlySet<int> readSet)
    {
        ModuleRows.Clear();

        int totalRead = 0, totalAll = 0;

        foreach (var m in modules.OrderBy(m => m.OrderIndex))
        {
            var topicIds = m.Sections
                .SelectMany(s => s.Topics)
                .Select(t => t.Id)
                .ToList();

            int read = topicIds.Count(id => readSet.Contains(id));
            double pct = topicIds.Count > 0 ? (double)read / topicIds.Count * 100 : 0;

            ModuleRows.Add(new ModuleProgressRow(m.Title, read, topicIds.Count, pct));
            totalRead += read;
            totalAll  += topicIds.Count;
        }

        TopicsRead     = totalRead;
        TopicsTotal    = totalAll;
        ReadingPercent = totalAll > 0 ? (double)totalRead / totalAll * 100 : 0;
    }

    // ── Тесты ─────────────────────────────────────────────────────────────────

    private void BuildTestStats(IReadOnlyList<TestResult> results)
    {
        TestsTotal  = results.Count;
        TestsPassed = results.Count(r => r.IsPassed);
        AvgScore    = results.Count > 0 ? results.Average(r => r.Percentage) : 0;
        TotalStudyMinutes = results.Sum(r => r.DurationSeconds) / 60;

        OnPropertyChanged(nameof(AvgScoreText));
        OnPropertyChanged(nameof(TotalStudyText));

        TestStats.Clear();
        var byTopic = results
            .GroupBy(r => r.TopicId)
            .Select(g => new TestStatRow(
                TopicTitle:   g.First().Topic?.Title ?? $"Тема #{g.Key}",
                BestPercent:  g.Max(r => r.Percentage),
                Attempts:     g.Count(),
                LastAt:       g.Max(r => r.CompletedAt)))
            .OrderByDescending(r => r.LastAt)
            .Take(10);

        foreach (var row in byTopic)
            TestStats.Add(row);
    }

    // ── График активности ─────────────────────────────────────────────────────

    private void BuildActivity(
        IReadOnlyList<TestResult> results,
        IReadOnlySet<int>         readSet,
        IReadOnlyList<Module>     modules)
    {
        ActivityDays.Clear();

        // Считаем активность: тест пройден = +2, тема прочитана = +1
        // Для дней чтения у нас нет точных дат — используем только тесты
        var testsByDay = results
            .GroupBy(r => r.CompletedAt.Date)
            .ToDictionary(g => g.Key, g => g.Count() * 2);

        var today = DateTime.Today;
        int maxVal = 1;

        var days = Enumerable.Range(0, 14)
            .Select(i => today.AddDays(-13 + i))
            .ToList();

        foreach (var day in days)
        {
            int count = testsByDay.TryGetValue(day, out var c) ? c : 0;
            if (count > maxVal) maxVal = count;
            ActivityDays.Add(new ActivityDay(day, count));
        }

        MaxActivity = maxVal;

        // Подсчёт стрика — последовательных дней с активностью
        int streak = 0;
        for (int i = 13; i >= 0; i--)
        {
            var day = today.AddDays(-i);
            if (testsByDay.ContainsKey(day) && testsByDay[day] > 0)
                streak++;
            else if (i < 13)
                break;
        }
        StudyDaysStreak = streak;
    }

    // ── Достижения (бейджи) ───────────────────────────────────────────────────
    // Делегируем GamificationViewModel — он единственный источник правды.
    // ProgressViewModel больше не дублирует логику вычисления достижений.

    private async Task BuildBadgesAsync()
    {
        Badges.Clear();

        if (_gamification is null) return;

        // Обновляем данные геймификации перед отображением
        await _gamification.RefreshAsync();

        foreach (var item in _gamification.Achievements)
        {
            Badges.Add(new AchievementBadge(
                item.Emoji,
                item.Title,
                item.Description,
                item.IsUnlocked));
        }
    }
    // ── График баллов ────────────────────────────────────────────────────────

    private void BuildScoreHistory(IReadOnlyList<TestResult> results)
    {
        ScoreHistory.Clear();
        var sorted = results.OrderBy(r => r.CompletedAt).TakeLast(20).ToList();
        for (int i = 0; i < sorted.Count; i++)
        {
            var r = sorted[i];
            ScoreHistory.Add(new ScorePoint(
                Index:      i + 1,
                Percent:    r.Percentage,
                TopicTitle: r.Topic?.Title ?? $"Тема #{r.TopicId}",
                Date:       r.CompletedAt));
        }
        // No ScoreChartMax needed — we always use 0-100
    }

    // ── Слабые темы ───────────────────────────────────────────────────────────

    private void BuildWeakTopics(
        IReadOnlyList<TestResult> results,
        IReadOnlyList<Module> modules)
    {
        WeakTopics.Clear();

        // Build topic→module lookup
        var topicModule = modules
            .SelectMany(m => m.Sections.SelectMany(s => s.Topics)
                .Select(t => (t.Id, ModuleTitle: m.Title)))
            .ToDictionary(x => x.Id, x => x.ModuleTitle);

        var weak = results
            .GroupBy(r => r.TopicId)
            .Select(g => new
            {
                TopicTitle  = g.First().Topic?.Title ?? $"Тема #{g.Key}",
                ModuleTitle = topicModule.TryGetValue(g.Key, out var m) ? m : "—",
                Avg         = g.Average(r => r.Percentage),
                Attempts    = g.Count()
            })
            .Where(x => x.Avg < 70)
            .OrderBy(x => x.Avg)
            .Take(6);

        foreach (var w in weak)
            WeakTopics.Add(new WeakTopic(w.TopicTitle, w.ModuleTitle, w.Avg, w.Attempts));

        HasWeakTopics = WeakTopics.Count > 0;
    }

    // ── Тепловая карта ────────────────────────────────────────────────────────

    private void BuildHeatMap(IReadOnlyList<TestResult> results)
    {
        HeatCells.Clear();
        HeatWeeks.Clear();

        var testsByDay = results
            .GroupBy(r => r.CompletedAt.Date)
            .ToDictionary(g => g.Key, g => g.Count() * 2);

        var today  = DateTime.Today;
        // Start from Monday 13 weeks ago, fill 91 days
        var start  = today.AddDays(-90);
        // Align to Monday
        while (start.DayOfWeek != DayOfWeek.Monday)
            start = start.AddDays(-1);

        var current = new ObservableCollection<HeatCell>();
        var date    = start;
        while (date <= today)
        {
            testsByDay.TryGetValue(date, out var cnt);
            var cell = new HeatCell(date, date <= today ? cnt : 0);
            HeatCells.Add(cell);
            current.Add(cell);

            if (current.Count == 7)
            {
                HeatWeeks.Add(current);
                current = new ObservableCollection<HeatCell>();
            }
            date = date.AddDays(1);
        }
        // Pad last week
        while (current.Count > 0 && current.Count < 7)
        {
            current.Add(new HeatCell(date, 0));
            date = date.AddDays(1);
        }
        if (current.Count > 0)
            HeatWeeks.Add(current);
    }

    // ── Среднее время на тест ─────────────────────────────────────────────────

    private void BuildAvgTime(
        IReadOnlyList<TestResult> results,
        IReadOnlyList<Module> modules)
    {
        if (results.Count == 0) { AvgTestMinutes = 0; AvgTimeComparison = ""; return; }

        double avgSec = results.Average(r => r.DurationSeconds);
        AvgTestMinutes = avgSec / 60.0;
        OnPropertyChanged(nameof(AvgTestTimeText));

        // Compare with recommended (EstimatedMinutes from topics)
        var topicEstimates = modules
            .SelectMany(m => m.Sections.SelectMany(s => s.Topics))
            .ToDictionary(t => t.Id, t => t.EstimatedMinutes);

        var compared = results
            .Where(r => topicEstimates.ContainsKey(r.TopicId))
            .Select(r => new
            {
                Actual      = r.DurationSeconds / 60.0,
                Recommended = (double)topicEstimates[r.TopicId]
            })
            .ToList();

        if (compared.Count == 0) { AvgTimeComparison = ""; return; }

        double avgActual = compared.Average(x => x.Actual);
        double avgRec    = compared.Average(x => x.Recommended);
        double diff      = avgActual - avgRec;

        AvgTimeComparison = diff switch
        {
            < -3  => $"⚡ на {Math.Abs(diff):F0} мин быстрее рекомендованного",
            > 3   => $"🐢 на {diff:F0} мин медленнее рекомендованного",
            _     => "✅ в пределах нормы"
        };
    }

}