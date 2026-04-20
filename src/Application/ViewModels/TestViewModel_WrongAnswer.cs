// Файл: src/Application/ViewModels/TestViewModel_WrongAnswer.cs
// Partial-расширение TestViewModel — кнопка «Почему я ошибся?»

using EduMethodApp.Core.Interfaces;
using EduMethodApp.Core.Models;

namespace EduMethodApp.Application.ViewModels;

public partial class TestViewModel
{
    // ── AI-сервис ─────────────────────────────────────────────────────────────

    private IAiService? _aiExplain;

    private AsyncRelayCommand? _explainWrongAnswerCommand;
    public AsyncRelayCommand ExplainWrongAnswerCommand =>
        _explainWrongAnswerCommand ??= new AsyncRelayCommand((o, ct) => ExplainWrongAnswerAsync(o as UserAnswer, ct));

    /// <summary>
    /// Вызовите после создания ViewModel, чтобы подключить AI-сервис.
    /// </summary>
    public void SetAiService(IAiService ai) => _aiExplain = ai;

    // ── Состояние ─────────────────────────────────────────────────────────────

    private string? _wrongAnswerExplanation;
    public string? WrongAnswerExplanation
    {
        get => _wrongAnswerExplanation;
        private set => SetProperty(ref _wrongAnswerExplanation, value);
    }

    private bool _isExplanationLoading;
    public bool IsExplanationLoading
    {
        get => _isExplanationLoading;
        private set => SetProperty(ref _isExplanationLoading, value);
    }

    private bool _isExplanationVisible;
    public bool IsExplanationVisible
    {
        get => _isExplanationVisible;
        private set => SetProperty(ref _isExplanationVisible, value);
    }

    // ── Логика ────────────────────────────────────────────────────────────────

    public async Task ExplainWrongAnswerAsync(UserAnswer? userAnswer, CancellationToken ct = default)
    {
        if (userAnswer is null || userAnswer.IsCorrect) return;
        if (_aiExplain is null)
        {
            WrongAnswerExplanation = "⚠️ AI-сервис не подключён. Вызовите SetAiService().";
            IsExplanationVisible   = true;
            return;
        }

        IsExplanationLoading   = true;
        IsExplanationVisible   = false;
        WrongAnswerExplanation = null;

        try
        {
            var question = userAnswer.Question;
            var options  = question.Answers.Select(a => a.Text).ToList();

            var selectedAnswerId = userAnswer.Selections.FirstOrDefault()?.AnswerId ?? -1;
            var selectedIndex    = question.Answers
                .Select((a, i) => (a, i))
                .FirstOrDefault(x => x.a.Id == selectedAnswerId).i;

            var correctIndex = question.Answers
                .Select((a, i) => (a, i))
                .FirstOrDefault(x => x.a.IsCorrect).i;

            var explanation = await _aiExplain.ExplainWrongAnswerAsync(
                questionText:        question.Text,
                options:             options,
                selectedIndex:       selectedIndex,
                correctIndex:        correctIndex,
                existingExplanation: question.Explanation,
                ct:                  ct);

            WrongAnswerExplanation = explanation;
            IsExplanationVisible   = true;
        }
        catch (Exception ex)
        {
            WrongAnswerExplanation = $"⚠️ Не удалось получить объяснение: {ex.Message}";
            IsExplanationVisible   = true;
        }
        finally
        {
            IsExplanationLoading = false;
        }
    }
}
