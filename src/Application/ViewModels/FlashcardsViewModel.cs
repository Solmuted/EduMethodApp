// Файл: src/Application/ViewModels/FlashcardsViewModel.cs

using System.Collections.ObjectModel;
using EduMethodApp.Core.Interfaces;
using EduMethodApp.Core.Models;

namespace EduMethodApp.Application.ViewModels;

public class FlashcardsViewModel : BaseViewModel
{
    private readonly IAiService _aiFlashcards;

    public FlashcardsViewModel(IAiService ai)
    {
        _aiFlashcards = ai;

        FlipCommand    = new RelayCommand(Flip);
        NextCommand    = new RelayCommand(Next,    () => HasNext);
        PrevCommand    = new RelayCommand(Prev,    () => HasPrev);
        ShuffleCommand = new RelayCommand(Shuffle, () => _cards.Count > 0);
        LoadCommand    = new AsyncRelayCommand((o, ct) => LoadAsync(o as Topic, ct));
    }

    // ── Команды ───────────────────────────────────────────────────────────────

    public RelayCommand      FlipCommand    { get; }
    public RelayCommand      NextCommand    { get; }
    public RelayCommand      PrevCommand    { get; }
    public RelayCommand      ShuffleCommand { get; }
    public AsyncRelayCommand LoadCommand    { get; }

    // ── Состояние ─────────────────────────────────────────────────────────────

    private IReadOnlyList<FlashcardDto> _cards = [];
    public IReadOnlyList<FlashcardDto> Cards
    {
        get => _cards;
        private set
        {
            if (SetProperty(ref _cards, value))
            {
                OnPropertyChanged(nameof(Current));
                OnPropertyChanged(nameof(HasPrev));
                OnPropertyChanged(nameof(HasNext));
                OnPropertyChanged(nameof(ProgressText));
            }
        }
    }

    private int _currentIndex;
    public int CurrentIndex
    {
        get => _currentIndex;
        private set
        {
            if (SetProperty(ref _currentIndex, value))
            {
                OnPropertyChanged(nameof(Current));
                OnPropertyChanged(nameof(HasPrev));
                OnPropertyChanged(nameof(HasNext));
                OnPropertyChanged(nameof(ProgressText));
            }
        }
    }

    private bool _isFlipped;
    public bool IsFlipped
    {
        get => _isFlipped;
        private set
        {
            if (SetProperty(ref _isFlipped, value))
            {
                OnPropertyChanged(nameof(FrontText));
                OnPropertyChanged(nameof(BackText));
            }
        }
    }

    private bool _isLoading;
    public bool IsLoading { get => _isLoading; private set => SetProperty(ref _isLoading, value); }

    private string? _flashcardError;
    public string? FlashcardError { get => _flashcardError; private set => SetProperty(ref _flashcardError, value); }

    private string _topicTitle = string.Empty;
    public string TopicTitle { get => _topicTitle; private set => SetProperty(ref _topicTitle, value); }

    // ── Вычисляемые свойства ─────────────────────────────────────────────────

    public FlashcardDto? Current      => Cards.Count > 0 ? Cards[CurrentIndex] : null;
    public bool          HasPrev      => CurrentIndex > 0;
    public bool          HasNext      => CurrentIndex < Cards.Count - 1;
    public string        ProgressText => Cards.Count > 0 ? $"{CurrentIndex + 1} / {Cards.Count}" : "—";

    public string FrontText => Current?.Question ?? string.Empty;
    public string BackText  => Current?.Answer   ?? string.Empty;

    // ── Реализация команд ────────────────────────────────────────────────────

    private void Flip() => IsFlipped = !IsFlipped;

    private void Next()
    {
        if (HasNext) { CurrentIndex++; IsFlipped = false; }
    }

    private void Prev()
    {
        if (HasPrev) { CurrentIndex--; IsFlipped = false; }
    }

    private void Shuffle()
    {
        if (Cards.Count == 0) return;
        Cards        = Cards.OrderBy(_ => Random.Shared.Next()).ToList();
        CurrentIndex = 0;
        IsFlipped    = false;
    }

    private async Task LoadAsync(Topic? topic, CancellationToken ct = default)
    {
        if (topic is null) return;

        IsLoading      = true;
        FlashcardError = null;
        TopicTitle     = topic.Title;

        try
        {
            var result = await _aiFlashcards.GenerateFlashcardsAsync(topic.Title, topic.Content, count: 10);

            if (result.Count == 0)
            {
                FlashcardError = "AI не смог сгенерировать флешкарты. Попробуйте ещё раз.";
                return;
            }

            Cards        = result;
            CurrentIndex = 0;
            IsFlipped    = false;
        }
        catch (OperationCanceledException)
        {
            FlashcardError = "Генерация отменена.";
        }
        catch (Exception ex)
        {
            FlashcardError = $"Ошибка: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }
}
