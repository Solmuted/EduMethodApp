// Файл: src/Application/ViewModels/AdaptiveTestViewModel.cs

using EduMethodApp.Core.Interfaces;
using EduMethodApp.Core.Models;

namespace EduMethodApp.Application.ViewModels;

public class AdaptiveTestViewModel : BaseViewModel
{
    private readonly IAiService             _aiAdaptive;
    private readonly ITestResultRepository  _testResultsRepo;

    public AdaptiveTestViewModel(IAiService ai, ITestResultRepository testResults)
    {
        _aiAdaptive      = ai;
        _testResultsRepo = testResults;

        GenerateCommand = new AsyncRelayCommand((o, ct) => GenerateAsync(o, ct));
    }

    // ── Команды ───────────────────────────────────────────────────────────────

    public AsyncRelayCommand GenerateCommand { get; }

    // ── Состояние ─────────────────────────────────────────────────────────────

    private IReadOnlyList<GeneratedQuestion> _adaptiveQuestions = [];
    public IReadOnlyList<GeneratedQuestion> AdaptiveQuestions
    {
        get => _adaptiveQuestions;
        private set => SetProperty(ref _adaptiveQuestions, value);
    }

    private bool _isAdaptiveLoading;
    public bool IsAdaptiveLoading
    {
        get => _isAdaptiveLoading;
        private set => SetProperty(ref _isAdaptiveLoading, value);
    }

    private string? _adaptiveError;
    public string? AdaptiveError
    {
        get => _adaptiveError;
        private set => SetProperty(ref _adaptiveError, value);
    }

    private string _statusText = string.Empty;
    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    // ── Логика ────────────────────────────────────────────────────────────────

    /// <summary>
    /// Передайте кортеж (int UserId, string TopicTitle, string TopicContent) в качестве параметра.
    /// </summary>
    private async Task GenerateAsync(object? parameter, CancellationToken ct = default)
    {
        if (parameter is not (int userId, string topicTitle, string topicContent))
            return;

        IsAdaptiveLoading = true;
        AdaptiveError     = null;
        AdaptiveQuestions = [];

        try
        {
            var history = await _testResultsRepo.GetByUserAsync(userId, ct);

            var weakTopics = history
                .GroupBy(r => r.Topic?.Title ?? $"Тема #{r.TopicId}")
                .Select(g => new WeakTopicInfo(
                    TopicTitle:  g.Key,
                    BestPercent: g.Max(r => r.Percentage),
                    Attempts:    g.Count()))
                .Where(t => t.BestPercent < 70)
                .OrderBy(t => t.BestPercent)
                .Take(5)
                .ToList();

            if (weakTopics.Count == 0)
                StatusText = "Отличный результат! Слабых тем не найдено. Генерируем стандартные вопросы.";
            else
            {
                var names = string.Join(", ", weakTopics.Select(t => $"«{t.TopicTitle}»"));
                StatusText = $"Найдены слабые темы: {names}. AI подготовил прицельные вопросы.";
            }

            var result = await _aiAdaptive.GenerateAdaptiveQuestionsAsync(weakTopics, topicContent, count: 5, ct);

            if (result.Count == 0)
            {
                AdaptiveError = "AI не смог сгенерировать вопросы. Попробуйте ещё раз.";
                return;
            }

            AdaptiveQuestions = result;
        }
        catch (OperationCanceledException)
        {
            AdaptiveError = "Генерация отменена.";
        }
        catch (Exception ex)
        {
            AdaptiveError = $"Ошибка: {ex.Message}";
        }
        finally
        {
            IsAdaptiveLoading = false;
        }
    }
}
