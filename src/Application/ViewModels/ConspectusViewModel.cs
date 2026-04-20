// ─── ConspectusViewModel.cs ── переработанная версия ─────────────────────────
using System.Collections.ObjectModel;
using EduMethodApp.Core.Interfaces;
using EduMethodApp.Core.Models;

namespace EduMethodApp.Application.ViewModels;

// ── Карточка одного конспекта ─────────────────────────────────────────────────

public class ConspectusCardViewModel : BaseViewModel
{
    public Conspectus Conspectus { get; }

    public int    Id          => Conspectus.Id;
    public string Title       => Conspectus.Title;
    public string Description => Conspectus.Description;
    public string IconEmoji   => Conspectus.IconEmoji;
    public string ModuleTitle => Conspectus.Module?.Title ?? string.Empty;
    public string? TopicTitle => Conspectus.Topic?.Title;
    public bool   HasTopic    => Conspectus.TopicId.HasValue && Conspectus.Topic is not null;
    public string FilePath    => Conspectus.FilePath;
    public bool   HasFile     => !string.IsNullOrWhiteSpace(Conspectus.FilePath);
    public string AddedDate   => Conspectus.CreatedAt.ToString("dd.MM.yyyy");
    public string ShortModule => ShortenModule(Conspectus.Module?.Title ?? "");

    private int _downloadCount;
    public int DownloadCount
    {
        get => _downloadCount;
        set => SetProperty(ref _downloadCount, value);
    }

    public RelayCommand DownloadCommand { get; }
    public RelayCommand OpenCommand     { get; }

    public ConspectusCardViewModel(
        Conspectus c,
        Action<ConspectusCardViewModel> onDownload,
        Action<ConspectusCardViewModel> onOpen)
    {
        Conspectus      = c;
        _downloadCount  = c.DownloadCount;
        DownloadCommand = new RelayCommand(() => onDownload(this));
        OpenCommand     = new RelayCommand(() => onOpen(this));
    }

    private static string ShortenModule(string title)
    {
        var parts = title.Split(' ');
        return parts.Length > 0 ? parts[0] : title;
    }
}

// ── Главный ViewModel ─────────────────────────────────────────────────────────

public class ConspectusViewModel : BaseViewModel
{
    private readonly IConspectusRepository _repo;
    private readonly IModuleRepository     _modules;

    private readonly List<ConspectusCardViewModel> _allCards = new();

    // ── Коллекции ─────────────────────────────────────────────────────────────
    public ObservableCollection<ConspectusCardViewModel> FilteredCards { get; } = new();
    public ObservableCollection<ConspectusCardViewModel> PopularCards  { get; } = new();
    public ObservableCollection<ConspectusCardViewModel> NewestCards   { get; } = new();
    public ObservableCollection<FilterOption>            ModuleFilters { get; } = new();
    public ObservableCollection<FilterOption>            TopicFilters  { get; } = new();

    // ── Фильтр по модулю ──────────────────────────────────────────────────────
    private FilterOption? _selectedModule;
    public FilterOption? SelectedModuleFilter
    {
        get => _selectedModule;
        set
        {
            if (SetProperty(ref _selectedModule, value))
            {
                RefreshTopicFilters();
                ApplyFilters();
            }
        }
    }

    // ── Фильтр по теме ────────────────────────────────────────────────────────
    private FilterOption? _selectedTopic;
    public FilterOption? SelectedTopicFilter
    {
        get => _selectedTopic;
        set
        {
            if (SetProperty(ref _selectedTopic, value))
                ApplyFilters();
        }
    }

    // ── Сортировка ────────────────────────────────────────────────────────────
    private string _sortMode = "Popular";
    public string SortMode
    {
        get => _sortMode;
        private set
        {
            if (SetProperty(ref _sortMode, value))
            {
                OnPropertyChanged(nameof(IsSortPopular));
                OnPropertyChanged(nameof(IsSortNewest));
                ApplyFilters();
            }
        }
    }
    public bool IsSortPopular => _sortMode == "Popular";
    public bool IsSortNewest  => _sortMode == "Newest";

    // ── Поиск ─────────────────────────────────────────────────────────────────
    private string _searchQuery = string.Empty;
    public string SearchQuery
    {
        get => _searchQuery;
        set
        {
            if (SetProperty(ref _searchQuery, value))
            {
                OnPropertyChanged(nameof(HasSearchQuery));
                ScheduleSearch();
            }
        }
    }

    /// <summary>True когда строка поиска непустая — управляет видимостью placeholder.</summary>
    public bool HasSearchQuery => !string.IsNullOrEmpty(_searchQuery);

    private readonly DebounceHelper _debounce = new(delayMs: 300);

    // ── Состояния ─────────────────────────────────────────────────────────────
    public bool IsEmpty    => !IsBusy && FilteredCards.Count == 0 && _allCards.Count > 0;
    public bool IsNoData   => !IsBusy && _allCards.Count == 0;
    public int  TotalCount => FilteredCards.Count;
    public bool HasCards   => !IsBusy && FilteredCards.Count > 0;
    public int  TotalAll       => _allCards.Count;
    public int  TotalDownloads => _allCards.Sum(c => c.DownloadCount);
    public int  WithFileCount  => _allCards.Count(c => c.HasFile);
    public bool HasPopular => !IsBusy && PopularCards.Count > 0;
    public bool HasNewest  => !IsBusy && NewestCards.Count > 0;

    // ── Статус действия ───────────────────────────────────────────────────────
    private string _actionStatus = string.Empty;
    public string ActionStatus
    {
        get => _actionStatus;
        set
        {
            if (SetProperty(ref _actionStatus, value))
                OnPropertyChanged(nameof(HasActionStatus));
        }
    }
    public bool HasActionStatus => !string.IsNullOrEmpty(_actionStatus);

    // ── Команды ───────────────────────────────────────────────────────────────
    public IAsyncCommand  LoadCommand         { get; }
    public RelayCommand   SortPopularCommand  { get; }
    public RelayCommand   SortNewestCommand   { get; }
    public RelayCommand   ClearFiltersCommand { get; }

    public ConspectusViewModel(IConspectusRepository repo, IModuleRepository modules)
    {
        _repo    = repo;
        _modules = modules;

        LoadCommand         = new AsyncRelayCommand((_, ct) => LoadAsync(ct));
        SortPopularCommand  = new RelayCommand(() => SortMode = "Popular");
        SortNewestCommand   = new RelayCommand(() => SortMode = "Newest");
        ClearFiltersCommand = new RelayCommand(ClearFilters);
    }

    // ── Загрузка ──────────────────────────────────────────────────────────────

    private async Task LoadAsync(CancellationToken ct = default)
    {
        await RunSafeAsync(async () =>
        {
            var all     = await _repo.GetAllAsync(ct);
            var modules = await _modules.GetModulesWithSectionsAsync(ct);

            _allCards.Clear();
            foreach (var c in all)
                _allCards.Add(new ConspectusCardViewModel(c, OnDownload, OnOpen));

            // Модульные фильтры
            ModuleFilters.Clear();
            ModuleFilters.Add(new FilterOption(0, "Все модули"));
            foreach (var m in modules)
                ModuleFilters.Add(new FilterOption(m.Id, m.Title));

            // Не вызываем SelectedModuleFilter setter — чтобы не триггерить двойную
            // фильтрацию, выставляем поле напрямую и сбрасываем темы вручную
            _selectedModule = ModuleFilters[0];
            OnPropertyChanged(nameof(SelectedModuleFilter));
            RefreshTopicFilters();

            RefreshPopularAndNewest();
            ApplyFilters();
            OnPropertyChanged(nameof(TotalAll));
            OnPropertyChanged(nameof(TotalDownloads));
            OnPropertyChanged(nameof(WithFileCount));
        });
    }

    // ── Фильтрация ────────────────────────────────────────────────────────────

    private void RefreshTopicFilters()
    {
        var moduleId = _selectedModule?.Id ?? 0;
        var topics = _allCards
            .Where(c => moduleId == 0 || c.Conspectus.ModuleId == moduleId)
            .Where(c => c.HasTopic)
            .Select(c => new FilterOption(c.Conspectus.TopicId!.Value, c.TopicTitle!))
            .DistinctBy(f => f.Id)
            .OrderBy(f => f.Label)
            .ToList();

        TopicFilters.Clear();
        TopicFilters.Add(new FilterOption(0, "Все темы"));
        foreach (var t in topics)
            TopicFilters.Add(t);

        // Сбрасываем тему без вызова ApplyFilters (она вызовется после)
        _selectedTopic = TopicFilters[0];
        OnPropertyChanged(nameof(SelectedTopicFilter));
    }

    private void ApplyFilters()
    {
        var src = _allCards.AsEnumerable();

        // Поиск
        var q = _searchQuery.Trim().ToLowerInvariant();
        if (!string.IsNullOrEmpty(q))
            src = src.Where(c =>
                c.Title.ToLowerInvariant().Contains(q) ||
                c.Description.ToLowerInvariant().Contains(q) ||
                c.ModuleTitle.ToLowerInvariant().Contains(q) ||
                (c.TopicTitle?.ToLowerInvariant().Contains(q) ?? false));

        // Модуль
        if (_selectedModule?.Id > 0)
            src = src.Where(c => c.Conspectus.ModuleId == _selectedModule.Id);

        // Тема
        if (_selectedTopic?.Id > 0)
            src = src.Where(c => c.Conspectus.TopicId == _selectedTopic.Id);

        // Сортировка
        src = _sortMode == "Popular"
            ? src.OrderByDescending(c => c.DownloadCount)
            : src.OrderByDescending(c => c.Conspectus.CreatedAt);

        FilteredCards.Clear();
        foreach (var c in src)
            FilteredCards.Add(c);

        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(IsNoData));
        OnPropertyChanged(nameof(TotalCount));
        OnPropertyChanged(nameof(HasCards));
    }

    private void ClearFilters()
    {
        _searchQuery = string.Empty;
        OnPropertyChanged(nameof(SearchQuery));

        _selectedModule = ModuleFilters.FirstOrDefault();
        OnPropertyChanged(nameof(SelectedModuleFilter));
        RefreshTopicFilters();

        SortMode = "Popular";
        ApplyFilters();
    }

    private void ScheduleSearch()
        => _debounce.ScheduleOnUi(ApplyFilters, System.Windows.Application.Current.Dispatcher);

    // ── Действия ──────────────────────────────────────────────────────────────

    private void OnDownload(ConspectusCardViewModel card) => _ = DownloadAsync(card);
    private void OnOpen(ConspectusCardViewModel card)     => _ = OpenFileAsync(card);

    private async Task DownloadAsync(ConspectusCardViewModel card)
    {
        if (string.IsNullOrWhiteSpace(card.FilePath))
        {
            ActionStatus = $"⚠️ Файл для «{card.Title}» ещё не прикреплён";
            _ = ClearStatusAfterDelay();
            return;
        }

        try
        {
            var downloads = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            System.IO.Directory.CreateDirectory(downloads);

            var src = System.IO.Path.IsPathRooted(card.FilePath)
                ? card.FilePath
                : System.IO.Path.Combine(
                    System.IO.Path.GetDirectoryName(
                        System.Reflection.Assembly.GetExecutingAssembly().Location) ?? ".",
                    card.FilePath);

            if (!System.IO.File.Exists(src))
            {
                ActionStatus = $"⚠️ Файл не найден: {System.IO.Path.GetFileName(src)}";
                _ = ClearStatusAfterDelay();
                return;
            }

            var dest = System.IO.Path.Combine(downloads, System.IO.Path.GetFileName(src));
            System.IO.File.Copy(src, dest, overwrite: true);

            await _repo.IncrementDownloadAsync(card.Id);
            card.DownloadCount++;
            RefreshPopularAndNewest();
            OnPropertyChanged(nameof(TotalDownloads));

            ActionStatus = $"✅ Скачано: {System.IO.Path.GetFileName(dest)}";
        }
        catch (Exception ex)
        {
            ActionStatus = $"❌ Ошибка скачивания: {ex.Message}";
        }
        _ = ClearStatusAfterDelay();
    }

    private async Task OpenFileAsync(ConspectusCardViewModel card)
    {
        if (string.IsNullOrWhiteSpace(card.FilePath))
        {
            ActionStatus = $"⚠️ Файл для «{card.Title}» ещё не прикреплён";
            _ = ClearStatusAfterDelay();
            return;
        }

        try
        {
            var path = System.IO.Path.IsPathRooted(card.FilePath)
                ? card.FilePath
                : System.IO.Path.Combine(
                    System.IO.Path.GetDirectoryName(
                        System.Reflection.Assembly.GetExecutingAssembly().Location) ?? ".",
                    card.FilePath);

            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = path, UseShellExecute = true
            });

            await _repo.IncrementDownloadAsync(card.Id);
            card.DownloadCount++;
            RefreshPopularAndNewest();
        }
        catch (Exception ex)
        {
            ActionStatus = $"❌ Ошибка открытия: {ex.Message}";
            _ = ClearStatusAfterDelay();
        }
    }

    private void RefreshPopularAndNewest()
    {
        PopularCards.Clear();
        foreach (var c in _allCards.OrderByDescending(x => x.DownloadCount).Take(5))
            PopularCards.Add(c);

        NewestCards.Clear();
        foreach (var c in _allCards.OrderByDescending(x => x.Conspectus.CreatedAt).Take(5))
            NewestCards.Add(c);

        OnPropertyChanged(nameof(HasPopular));
        OnPropertyChanged(nameof(HasNewest));
    }

    private async Task ClearStatusAfterDelay()
    {
        await Task.Delay(4000);
        if (!string.IsNullOrEmpty(_actionStatus))
            ActionStatus = string.Empty;
    }
}

// ── Вспомогательный тип ───────────────────────────────────────────────────────
public record FilterOption(int Id, string Label);
