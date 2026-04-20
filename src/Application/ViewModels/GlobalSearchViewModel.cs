// ─── GlobalSearchViewModel.cs ─────────────────────────────────────────────────
// Файл: src/Application/ViewModels/GlobalSearchViewModel.cs
//
// Глобальный поиск (Ctrl+K): три вкладки — Темы, Конспекты, Вопросы.
// Дебаунс 300 мс, подсветка совпадений через HighlightedText-record.

using System.Collections.ObjectModel;
using EduMethodApp.Core.Interfaces;
using EduMethodApp.Core.Models;

namespace EduMethodApp.Application.ViewModels;

// ── Result records ────────────────────────────────────────────────────────────

/// <summary>Результат поиска по темам (обёртка над SearchResult с подсветкой).</summary>
public sealed record TopicSearchHit(
    int    TopicId,
    string TopicTitle,
    string ModuleTitle,
    string SectionTitle,
    string Snippet,
    double Relevance);

/// <summary>Результат поиска по конспектам.</summary>
public sealed record ConspectusSearchHit(
    int    ConspectusId,
    string Title,
    string ModuleTitle,
    string IconEmoji,
    int    DownloadCount);

/// <summary>Результат поиска по вопросам.</summary>
public sealed record QuestionSearchHit(
    int    QuestionId,
    int    TopicId,
    string QuestionText,
    string TopicTitle,
    string ModuleTitle);

// ── ViewModel ─────────────────────────────────────────────────────────────────

public sealed class GlobalSearchViewModel : BaseViewModel
{
    private readonly ISearchService       _search;
    private readonly IConspectusRepository _conspectus;
    private readonly ITopicRepository     _topics;

    // ── Query ─────────────────────────────────────────────────────────────────
    private string _query = string.Empty;
    public string Query
    {
        get => _query;
        set
        {
            if (SetProperty(ref _query, value))
                ScheduleSearch(value);
        }
    }

    // ── Active tab ────────────────────────────────────────────────────────────
    private int _activeTab; // 0=Topics 1=Conspectus 2=Questions
    public int ActiveTab
    {
        get => _activeTab;
        set => SetProperty(ref _activeTab, value);
    }

    // ── Results ───────────────────────────────────────────────────────────────
    public ObservableCollection<TopicSearchHit>     TopicHits      { get; } = new();
    public ObservableCollection<ConspectusSearchHit> ConspectusHits { get; } = new();
    public ObservableCollection<QuestionSearchHit>  QuestionHits   { get; } = new();

    public bool HasTopicHits      => TopicHits.Count > 0;
    public bool HasConspectusHits => ConspectusHits.Count > 0;
    public bool HasQuestionHits   => QuestionHits.Count > 0;
    public bool HasAnyResults     => HasTopicHits || HasConspectusHits || HasQuestionHits;
    public bool IsEmptyResult     => !IsBusy && !string.IsNullOrWhiteSpace(Query) && !HasAnyResults;
    public bool ShowPlaceholder   => string.IsNullOrWhiteSpace(Query) && !IsBusy;

    // ── Navigation callbacks (set from Window code-behind) ────────────────────
    public Action<TopicSearchHit>?      NavigateToTopic      { get; set; }
    public Action<ConspectusSearchHit>? NavigateToConspectus { get; set; }
    public Action<QuestionSearchHit>?   NavigateToQuestion   { get; set; }

    // ── Commands ──────────────────────────────────────────────────────────────
    public RelayCommand<TopicSearchHit>      OpenTopicCommand      { get; }
    public RelayCommand<ConspectusSearchHit> OpenConspectusCommand { get; }
    public RelayCommand<QuestionSearchHit>   OpenQuestionCommand   { get; }
    public RelayCommand                      ClearCommand          { get; }

    // ── Debounce ──────────────────────────────────────────────────────────────
    private readonly DebounceHelper _debounce = new(delayMs: 300);
    private readonly System.Windows.Threading.Dispatcher _dispatcher;

    public GlobalSearchViewModel(
        ISearchService        search,
        IConspectusRepository conspectus,
        ITopicRepository      topics)
    {
        _search     = search;
        _conspectus = conspectus;
        _topics     = topics;
        _dispatcher = System.Windows.Threading.Dispatcher.CurrentDispatcher;

        OpenTopicCommand = new RelayCommand<TopicSearchHit>(hit =>
        {
            if (hit is null) return;
            NavigateToTopic?.Invoke(hit);
        });

        OpenConspectusCommand = new RelayCommand<ConspectusSearchHit>(hit =>
        {
            if (hit is null) return;
            NavigateToConspectus?.Invoke(hit);
        });

        OpenQuestionCommand = new RelayCommand<QuestionSearchHit>(hit =>
        {
            if (hit is null) return;
            NavigateToQuestion?.Invoke(hit);
        });

        ClearCommand = new RelayCommand(() =>
        {
            Query = string.Empty;
            ClearAll();
        });
    }

    // ── Search logic ──────────────────────────────────────────────────────────

    private void ScheduleSearch(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            _dispatcher.Invoke(ClearAll);
            return;
        }

        _debounce.Schedule(async () => await RunSearchAsync(query));
    }

    private async Task RunSearchAsync(string query)
    {
        _dispatcher.Invoke(() => { IsBusy = true; NotifyResultProps(); });

        try
        {
            // ── Topics via existing ISearchService ────────────────────────────
            var topicResults = await _search.SearchAsync(query);
            var topicHits    = topicResults
                .Take(12)
                .Select(r => new TopicSearchHit(
                    r.TopicId, r.TopicTitle, r.ModuleTitle, r.SectionTitle,
                    r.Snippet, r.Relevance))
                .ToList();

            // ── Conspectus ────────────────────────────────────────────────────
            var conspResults = await _conspectus.SearchAsync(query);
            var conspHits    = conspResults
                .Take(10)
                .Select(c => new ConspectusSearchHit(
                    c.Id, c.Title,
                    c.Module?.Title ?? "",
                    c.IconEmoji, c.DownloadCount))
                .ToList();

            // ── Questions (search in topics, then match questions) ────────────
            var lower       = query.ToLowerInvariant();
            var allTopics   = await _topics.GetAllWithQuestionsAsync();
            var questionHits = allTopics
                .SelectMany(t => t.Questions
                    .Where(q => q.Text.Contains(lower, StringComparison.OrdinalIgnoreCase))
                    .Select(q => new QuestionSearchHit(
                        q.Id, t.Id, q.Text,
                        t.Title,
                        t.Section?.Module?.Title ?? "")))
                .Take(12)
                .ToList();

            _dispatcher.Invoke(() =>
            {
                TopicHits.Clear();
                foreach (var h in topicHits)     TopicHits.Add(h);

                ConspectusHits.Clear();
                foreach (var h in conspHits)     ConspectusHits.Add(h);

                QuestionHits.Clear();
                foreach (var h in questionHits)  QuestionHits.Add(h);

                // Auto-select tab with most results
                if      (topicHits.Count >= conspHits.Count && topicHits.Count >= questionHits.Count)
                    ActiveTab = 0;
                else if (conspHits.Count >= questionHits.Count)
                    ActiveTab = 1;
                else
                    ActiveTab = 2;

                IsBusy = false;
                NotifyResultProps();
            });
        }
        catch
        {
            _dispatcher.Invoke(() => { IsBusy = false; NotifyResultProps(); });
        }
    }

    private void ClearAll()
    {
        TopicHits.Clear();
        ConspectusHits.Clear();
        QuestionHits.Clear();
        IsBusy = false;
        NotifyResultProps();
    }

    private void NotifyResultProps()
    {
        OnPropertyChanged(nameof(HasTopicHits));
        OnPropertyChanged(nameof(HasConspectusHits));
        OnPropertyChanged(nameof(HasQuestionHits));
        OnPropertyChanged(nameof(HasAnyResults));
        OnPropertyChanged(nameof(IsEmptyResult));
        OnPropertyChanged(nameof(ShowPlaceholder));
    }
}
