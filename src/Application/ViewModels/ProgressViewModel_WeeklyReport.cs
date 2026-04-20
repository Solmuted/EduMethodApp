// Файл: src/Application/ViewModels/ProgressViewModel_WeeklyReport.cs
// Partial-расширение ProgressViewModel — добавляет AI еженедельный отчёт.

using EduMethodApp.Core.Interfaces;

namespace EduMethodApp.Application.ViewModels;

public partial class ProgressViewModel
{
    // ── AI-сервис ─────────────────────────────────────────────────────────────

    private IAiService? _aiReport;

    private AsyncRelayCommand? _generateWeeklyReportCommand;
    public AsyncRelayCommand GenerateWeeklyReportCommand =>
        _generateWeeklyReportCommand ??= new AsyncRelayCommand((_, ct) => GenerateWeeklyReportAsync(ct));

    /// <summary>
    /// Вызовите после создания ViewModel, чтобы подключить AI-сервис.
    /// </summary>
    public void SetAiService(IAiService ai) => _aiReport = ai;

    // ── Состояние ─────────────────────────────────────────────────────────────

    private string _weeklyReport = string.Empty;
    public string WeeklyReport
    {
        get => _weeklyReport;
        private set => SetProperty(ref _weeklyReport, value);
    }

    private bool _isReportLoading;
    public bool IsReportLoading
    {
        get => _isReportLoading;
        private set => SetProperty(ref _isReportLoading, value);
    }

    private bool _isReportVisible;
    public bool IsReportVisible
    {
        get => _isReportVisible;
        private set => SetProperty(ref _isReportVisible, value);
    }

    private string? _reportErrorMessage;
    public string? ReportErrorMessage
    {
        get => _reportErrorMessage;
        private set => SetProperty(ref _reportErrorMessage, value);
    }

    // ── Логика ────────────────────────────────────────────────────────────────

    public async Task GenerateWeeklyReportAsync(CancellationToken ct = default)
    {
        if (_aiReport is null)
        {
            ReportErrorMessage = "AI-сервис не подключён. Вызовите SetAiService().";
            return;
        }

        IsReportLoading    = true;
        IsReportVisible    = false;
        ReportErrorMessage = null;

        try
        {
            var topicsThisWeek = ActivityDays
                .Where(d => d.Date >= DateTime.Today.AddDays(-7))
                .Sum(d => d.Count);

            var recentStats = TestStats
                .Where(s => s.LastAt >= DateTime.Today.AddDays(-7))
                .Select(s => new WeeklyTopicStat(s.TopicTitle, s.BestPercent, s.Attempts))
                .ToList();

            if (recentStats.Count == 0)
            {
                recentStats = TestStats
                    .OrderByDescending(s => s.LastAt)
                    .Take(5)
                    .Select(s => new WeeklyTopicStat(s.TopicTitle, s.BestPercent, s.Attempts))
                    .ToList();
            }

            var report = await _aiReport.GenerateWeeklyReportAsync(topicsThisWeek, recentStats, ct);

            WeeklyReport    = report;
            IsReportVisible = true;
        }
        catch (OperationCanceledException)
        {
            ReportErrorMessage = "Запрос отменён.";
        }
        catch (Exception ex)
        {
            ReportErrorMessage = $"Ошибка: {ex.Message}";
        }
        finally
        {
            IsReportLoading = false;
        }
    }
}
