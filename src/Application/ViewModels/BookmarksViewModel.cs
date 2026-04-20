// ─── BookmarksViewModel.cs ────────────────────────────────────────────────────
// Файл: src/Application/ViewModels/BookmarksViewModel.cs
//
// BookmarksViewModel    — список закладок с навигацией к теме
// SpacedRepetitionViewModel — список тем на повторение (Spaced Repetition)

using System.Collections.ObjectModel;
using EduMethodApp.Core.Interfaces;
using EduMethodApp.Infrastructure;

namespace EduMethodApp.Application.ViewModels;

// ── BookmarksViewModel ────────────────────────────────────────────────────────

public sealed class BookmarksViewModel : BaseViewModel
{
    private readonly IUserFeaturesService    _features;
    private readonly ITopicRepository        _topics;
    private readonly ICurrentUserService     _currentUser;
    private readonly INavigationService      _nav;
    private readonly Func<int, TopicViewModel> _topicVmFactory;

    public ObservableCollection<BookmarkItem> Bookmarks { get; } = new();

    public bool IsEmpty => Bookmarks.Count == 0 && !IsBusy;

    public AsyncRelayCommand LoadCommand { get; }

    public BookmarksViewModel(
        IUserFeaturesService      features,
        ITopicRepository          topics,
        ICurrentUserService       currentUser,
        INavigationService        nav,
        Func<int, TopicViewModel> topicVmFactory)
    {
        _features       = features;
        _topics         = topics;
        _currentUser    = currentUser;
        _nav            = nav;
        _topicVmFactory = topicVmFactory;

        LoadCommand = new AsyncRelayCommand(LoadAsync);
    }

    private async Task LoadAsync()
    {
        await RunSafeAsync(async () =>
        {
            Bookmarks.Clear();
            var uid     = _currentUser.CurrentUserId;
            var ids     = _features.GetBookmarkedTopicIds(uid);
            if (ids.Count == 0) { OnPropertyChanged(nameof(IsEmpty)); return; }

            foreach (var id in ids)
            {
                var topic = await _topics.GetWithQuestionsAsync(id);
                if (topic is null) continue;
                Bookmarks.Add(new BookmarkItem(
                    TopicId:       id,
                    Title:         topic.Title,
                    ModuleName:    topic.Section?.Module?.Title ?? "",
                    SectionName:   topic.Section?.Title ?? "",
                    OpenCommand:   new RelayCommand(() => OpenTopic(id)),
                    RemoveCommand: new RelayCommand(() => RemoveBookmark(id))
                ));
            }
            OnPropertyChanged(nameof(IsEmpty));
        });
    }

    private void OpenTopic(int topicId)
    {
        var vm = _topicVmFactory(topicId);
        _nav.NavigateTo(vm);
        vm.LoadCommand.Execute(null);
    }

    private void RemoveBookmark(int topicId)
    {
        var uid  = _currentUser.CurrentUserId;
        _features.SetBookmark(uid, topicId, false);
        var item = Bookmarks.FirstOrDefault(b => b.TopicId == topicId);
        if (item is not null)
        {
            Bookmarks.Remove(item);
            OnPropertyChanged(nameof(IsEmpty));
        }
    }
}

public sealed record BookmarkItem(
    int           TopicId,
    string        Title,
    string        ModuleName,
    string        SectionName,
    RelayCommand  OpenCommand,
    RelayCommand  RemoveCommand);

// ── SpacedRepetitionViewModel ─────────────────────────────────────────────────

public sealed class SpacedRepetitionViewModel : BaseViewModel
{
    private readonly IReadingProgressService  _progress;
    private readonly ITopicRepository         _topics;
    private readonly IModuleRepository        _modules;
    private readonly ICurrentUserService      _currentUser;
    private readonly INavigationService       _nav;
    private readonly Func<int, TopicViewModel> _topicVmFactory;

    public ObservableCollection<StaleTopicItem> StaleTopics { get; } = new();

    public bool IsEmpty   => StaleTopics.Count == 0 && !IsBusy;
    public int  StaleCount => StaleTopics.Count;

    public AsyncRelayCommand LoadCommand { get; }

    public SpacedRepetitionViewModel(
        IReadingProgressService   progress,
        ITopicRepository          topics,
        IModuleRepository         modules,
        ICurrentUserService       currentUser,
        INavigationService        nav,
        Func<int, TopicViewModel> topicVmFactory)
    {
        _progress       = progress;
        _topics         = topics;
        _modules        = modules;
        _currentUser    = currentUser;
        _nav            = nav;
        _topicVmFactory = topicVmFactory;

        LoadCommand = new AsyncRelayCommand(LoadAsync);
    }

    private async Task LoadAsync()
    {
        await RunSafeAsync(async () =>
        {
            StaleTopics.Clear();
            var uid     = _currentUser.CurrentUserId;
            var modules = await _modules.GetModulesWithSectionsAsync();
            var allIds  = modules
                .SelectMany(m => m.Sections)
                .SelectMany(s => s.Topics)
                .Select(t => t.Id)
                .ToList();

            var staleIds = _progress.GetStaleTopics(uid, allIds, daysAgo: 7);
            if (staleIds.Count == 0)
            {
                OnPropertyChanged(nameof(IsEmpty));
                OnPropertyChanged(nameof(StaleCount));
                return;
            }

            foreach (var id in staleIds)
            {
                var topic = await _topics.GetWithQuestionsAsync(id);
                if (topic is null) continue;

                var lastRead = _progress.GetLastReadAt(uid, id);
                var daysAgo  = lastRead.HasValue
                    ? (int)(DateTime.UtcNow - lastRead.Value).TotalDays
                    : (int?)null;

                StaleTopics.Add(new StaleTopicItem(
                    TopicId:     id,
                    Title:       topic.Title,
                    ModuleName:  topic.Section?.Module?.Title ?? "",
                    SectionName: topic.Section?.Title ?? "",
                    DaysAgo:     daysAgo,
                    OpenCommand: new RelayCommand(() => OpenTopic(id))
                ));
            }

            OnPropertyChanged(nameof(IsEmpty));
            OnPropertyChanged(nameof(StaleCount));
        });
    }

    private void OpenTopic(int topicId)
    {
        var vm = _topicVmFactory(topicId);
        _nav.NavigateTo(vm);
        vm.LoadCommand.Execute(null);
    }
}

public sealed record StaleTopicItem(
    int          TopicId,
    string       Title,
    string       ModuleName,
    string       SectionName,
    int?         DaysAgo,
    RelayCommand OpenCommand)
{
    public string DaysAgoText => DaysAgo.HasValue
        ? $"Не открывалась {DaysAgo} дн."
        : "Никогда не открывалась";
}
