using System.IO;
using System.Linq;
using System.Net;
using System.Collections.ObjectModel;
using System.Collections.Generic;
using System.Windows.Threading;
using EduMethodApp.Core.Enums;
using EduMethodApp.Core.Interfaces;
using EduMethodApp.Core.Models;
using Microsoft.Extensions.Logging;

namespace EduMethodApp.Application.ViewModels;

// ─── Navigation Service ───────────────────────────────────────────────────────

public interface INavigationService
{
    BaseViewModel Current { get; }
    void NavigateTo(BaseViewModel vm);
    void GoBack();
    bool CanGoBack { get; }
    /// <summary>Срабатывает после каждой смены страницы — для анимации перехода.</summary>
    event EventHandler? Navigated;
    /// <summary>Очищает стек навигации (вызывать при смене пользователя/выходе из профиля).</summary>
    void ClearHistory();
}

public class NavigationService : BaseViewModel, INavigationService
{
    private readonly Stack<BaseViewModel> _history = new();

    private BaseViewModel _current = null!;
    public BaseViewModel Current
    {
        get => _current;
        private set => SetProperty(ref _current, value);
    }

    public bool CanGoBack => _history.Count > 0;

    public event EventHandler? Navigated;

    public void NavigateTo(BaseViewModel vm)
    {
        if (_current is not null) _history.Push(_current);
        Current = vm;
        OnPropertyChanged(nameof(CanGoBack));
        Navigated?.Invoke(this, EventArgs.Empty);
    }

    public void GoBack()
    {
        if (_history.TryPop(out var prev))
        {
            Current = prev;
            OnPropertyChanged(nameof(CanGoBack));
            Navigated?.Invoke(this, EventArgs.Empty);
        }
    }

    public void ClearHistory()
    {
        _history.Clear();
        OnPropertyChanged(nameof(CanGoBack));
    }
}

// ─── Main Window ViewModel ────────────────────────────────────────────────────

public partial class MainViewModel : BaseViewModel
{
    private readonly INavigationService _nav;
    private readonly IThemeService _theme;
    private readonly ISearchService _search;
    private readonly DebounceHelper _debounce = new(delayMs: 350);

    public INavigationService Navigation => _nav;

    private bool _isDarkTheme;
    public bool IsDarkTheme
    {
        get => _isDarkTheme;
        set
        {
            if (SetProperty(ref _isDarkTheme, value))
                _theme.SetTheme(value ? AppTheme.Dark : AppTheme.Light);
        }
    }

    private string _searchQuery = string.Empty;
    public string SearchQuery
    {
        get => _searchQuery;
        set
        {
            SetProperty(ref _searchQuery, value);
            OnPropertyChanged(nameof(HasSearchResults));
            OnPropertyChanged(nameof(HasSearchQuery));
            ScheduleSearch(value);
        }
    }

    public ObservableCollection<SearchResult> SearchResults { get; } = new();
    public bool HasSearchResults => SearchResults.Count > 0 && !string.IsNullOrEmpty(SearchQuery);
    public bool HasSearchQuery   => !string.IsNullOrEmpty(SearchQuery);

    private GamificationViewModel? _gamification;
    public GamificationViewModel? Gamification
    {
        get => _gamification;
        set => SetProperty(ref _gamification, value);
    }

    public IAsyncCommand GoBackCommand { get; }

    // Set from MainWindow code-behind (needs access to DI factories)
    public Func<SearchResult, Task>? NavigateSearchResultHandler { get; set; }

    public RelayCommand<SearchResult> NavigateSearchResultCommand { get; }

    public MainViewModel(INavigationService nav, IThemeService theme, ISearchService search)
    {
        _nav = nav;
        _theme = theme;
        _search = search;

        // Синхронизация с текущей темой при запуске
        _isDarkTheme = theme.CurrentTheme == AppTheme.Dark;

        // Notify Popup binding whenever results collection changes
        SearchResults.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasSearchResults));

        GoBackCommand = new AsyncRelayCommand(
            async () => { _nav.GoBack(); await Task.CompletedTask; },
            () => _nav.CanGoBack);

        NavigateSearchResultCommand = new RelayCommand<SearchResult>(result =>
        {
            if (result is null) return;
            SearchQuery = string.Empty;
            SearchResults.Clear();
            OnPropertyChanged(nameof(HasSearchResults));
            NavigateSearchResultHandler?.Invoke(result);
        });
    }

    private void ScheduleSearch(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            SearchResults.Clear();
            OnPropertyChanged(nameof(HasSearchResults));
            return;
        }

        var dispatcher = System.Windows.Threading.Dispatcher.CurrentDispatcher;
        _debounce.ScheduleOnUi(async () =>
        {
            try
            {
                var results = await _search.SearchAsync(query);
                SearchResults.Clear();
                foreach (var r in results.Take(8)) SearchResults.Add(r);
                OnPropertyChanged(nameof(HasSearchResults));
            }
            catch (Exception ex)
            {
                ErrorMessage = ex.Message;
            }
        }, dispatcher);
    }
}

// ─── Modules List ViewModel ───────────────────────────────────────────────────

public partial class ModulesViewModel : BaseViewModel
{
    private readonly IModuleRepository _modules;
    private readonly INavigationService _nav;
    private readonly Func<int, TopicViewModel> _topicVmFactory;
    private readonly IModuleResourceRepository _resourceRepo;

    public ObservableCollection<Module> Modules { get; } = new();
    public ObservableCollection<BreadcrumbItem> Breadcrumbs { get; } = new();
    /// <summary>Ресурсы выбранного модуля (Excel, Word, PDF, ссылки).</summary>
    public ObservableCollection<ModuleResourceViewModel> ModuleResources { get; } = new();

    private Module? _selectedModule;
    public Module? SelectedModule
    {
        get => _selectedModule;
        set
        {
            if (SetProperty(ref _selectedModule, value))
            {
                UpdateBreadcrumbs(value, null, null);
                RefreshResources(value);
            }
        }
    }

    private Section? _selectedSection;
    public Section? SelectedSection
    {
        get => _selectedSection;
        set
        {
            if (SetProperty(ref _selectedSection, value))
                UpdateBreadcrumbs(SelectedModule, value, null);
        }
    }

    public AsyncRelayCommand LoadCommand { get; }
    public RelayCommand<Topic> OpenTopicCommand { get; }
    public RelayCommand<string[]> AddResourcesCommand { get; }

    public ModulesViewModel(
        IModuleRepository modules,
        INavigationService nav,
        Func<int, TopicViewModel> topicVmFactory,
        IModuleResourceRepository resourceRepo)
    {
        _modules = modules;
        _nav = nav;
        _topicVmFactory = topicVmFactory;
        _resourceRepo = resourceRepo;

        LoadCommand = new AsyncRelayCommand(LoadAsync);
        OpenTopicCommand = new RelayCommand<Topic>(topic =>
        {
            if (topic is null) return;
            _nav.NavigateTo(_topicVmFactory(topic.Id));
        });
        AddResourcesCommand = new RelayCommand<string[]>(files => _ = AddResourcesAsync(files));
    }

    private async Task LoadAsync()
    {
        await RunSafeAsync(async () =>
        {
            var data = await _modules.GetModulesWithSectionsAsync();
            Modules.Clear();
            foreach (var m in data) Modules.Add(m);
            if (Modules.Count > 0) SelectedModule = Modules[0];
        });
    }

    /// <summary>
    /// Добавляет файлы в текущий модуль через drag & drop.
    /// </summary>
    private async Task AddResourcesAsync(string[]? files)
    {
        if (files is null || SelectedModule is null) return;
        foreach (var path in files)
        {
            var ext  = System.IO.Path.GetExtension(path).ToLowerInvariant();
            var type = ext switch
            {
                ".xlsx" or ".xls" => ResourceType.Excel,
                ".docx" or ".doc" => ResourceType.Word,
                ".pdf"            => ResourceType.Pdf,
                _                 => ResourceType.Pdf
            };
            var resource = new ModuleResource
            {
                ModuleId  = SelectedModule.Id,
                Label     = System.IO.Path.GetFileNameWithoutExtension(path),
                Type      = type,
                FilePath  = path
            };
            var saved = await _resourceRepo.AddAsync(resource);
            ModuleResources.Add(new ModuleResourceViewModel(saved));
        }
    }

    private void RefreshResources(Module? module)
    {
        ModuleResources.Clear();
        if (module is null) return;
        foreach (var r in module.Resources)
            ModuleResources.Add(new ModuleResourceViewModel(r));
    }

    private void UpdateBreadcrumbs(Module? m, Section? s, Topic? t)
    {
        Breadcrumbs.Clear();
        Breadcrumbs.Add(new BreadcrumbItem("Главная", null));
        if (m is not null) Breadcrumbs.Add(new BreadcrumbItem(m.Title, m));
        if (s is not null) Breadcrumbs.Add(new BreadcrumbItem(s.Title, s));
        if (t is not null) Breadcrumbs.Add(new BreadcrumbItem(t.Title, t));
    }
}


// ─── ModuleResource ViewModel ─────────────────────────────────────────────────

/// <summary>
/// ViewModel для одного ресурса модуля (кнопка Excel / Word / PDF / ссылка).
/// Команда OpenCommand открывает файл через Process.Start или браузер для URL.
/// </summary>
public class ModuleResourceViewModel : BaseViewModel
{
    public ModuleResource Resource { get; }

    public string Label    => Resource.Label;
    public ResourceType Type => Resource.Type;

    /// <summary>Иконка-эмодзи для кнопки.</summary>
    public string Icon => Resource.Type switch
    {
        ResourceType.Excel => "📊",
        ResourceType.Word  => "📄",
        ResourceType.Pdf   => "📕",
        ResourceType.Link  => "🔗",
        _                  => "📎",
    };

    /// <summary>Подсказка для кнопки.</summary>
    public string Tooltip => Resource.Type == ResourceType.Link
        ? $"Открыть ссылку: {Resource.FilePath}"
        : $"Скачать / открыть: {System.IO.Path.GetFileName(Resource.FilePath)}";

    public RelayCommand OpenCommand { get; }

    public ModuleResourceViewModel(ModuleResource resource)
    {
        Resource    = resource;
        OpenCommand = new RelayCommand(Open);
    }

    private void Open()
    {
        try
        {
            var target = Resource.FilePath.Trim();
            if (string.IsNullOrEmpty(target)) return;

            // URL — открываем в браузере
            if (target.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                target.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName        = target,
                    UseShellExecute = true,
                });
                return;
            }

            // Относительный путь — разрешаем относительно папки приложения
            if (!System.IO.Path.IsPathRooted(target))
            {
                var appDir = System.IO.Path.GetDirectoryName(
                    System.Reflection.Assembly.GetExecutingAssembly().Location) ?? ".";
                target = System.IO.Path.Combine(appDir, target);
            }

            if (!System.IO.File.Exists(target))
            {
                ErrorMessage = $"Файл не найден: {target}";
                return;
            }

            // Файл — открываем ассоциированным приложением (Excel, Word, Acrobat и т.д.)
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName        = target,
                UseShellExecute = true,
            });
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Не удалось открыть ресурс: {ex.Message}";
        }
    }
}

public record BreadcrumbItem(string Title, object? Data);

// ─── Topic ViewModel ──────────────────────────────────────────────────────────

public partial class TopicViewModel : BaseViewModel
{
    private readonly ITopicRepository _topics;
    private readonly IAiService _ai;
    private readonly INavigationService _nav;
    private readonly Func<int, TestViewModel> _testVmFactory;
    private readonly int _topicId;
    private readonly IReadingProgressService _readingProgress;

    private Topic? _topic;
    public Topic? Topic { get => _topic; private set => SetProperty(ref _topic, value); }

    private string? _aiSummary;
    public string? AiSummary { get => _aiSummary; set => SetProperty(ref _aiSummary, value); }

    private bool _showSummary;
    public bool ShowSummary { get => _showSummary; set => SetProperty(ref _showSummary, value); }

    private string _chatInput = string.Empty;
    public string ChatInput { get => _chatInput; set => SetProperty(ref _chatInput, value); }

    public ObservableCollection<ChatMessage> ChatMessages { get; } = new();

    public AsyncRelayCommand LoadCommand { get; }
    public AsyncRelayCommand GenerateSummaryCommand { get; }
    public AsyncRelayCommand SendChatCommand { get; }
    public RelayCommand StartTestCommand { get; }
    public RelayCommand CancelSummaryCommand { get; }

    public TopicViewModel(
        ITopicRepository topics,
        IAiService ai,
        INavigationService nav,
        IReadingProgressService readingProgress,
        Func<int, TestViewModel> testVmFactory,
        int topicId)
    {
        _topics          = topics;
        _ai              = ai;
        _nav             = nav;
        _testVmFactory   = testVmFactory;
        _topicId         = topicId;
        _readingProgress = readingProgress;
        // DI factory calls SetProgressService(svc, currentUser) after construction
        // to inject the real ICurrentUserService. This default keeps the app working
        // even if the factory step is somehow skipped.
        SetProgressService(readingProgress, new EduMethodApp.Application.Services.CurrentUserService());

        LoadCommand = new AsyncRelayCommand(LoadAsync);
        GenerateSummaryCommand = new AsyncRelayCommand(GenerateSummaryAsync);
        SendChatCommand = new AsyncRelayCommand(SendChatAsync, () => !string.IsNullOrWhiteSpace(ChatInput));
        StartTestCommand = new RelayCommand(() => _nav.NavigateTo(_testVmFactory(_topicId)));
        CancelSummaryCommand = new RelayCommand(() =>
        {
            GenerateSummaryCommand.Cancel();
            IsBusy = false;
            if (string.IsNullOrWhiteSpace(AiSummary) || AiSummary == "Генерирую конспект…")
            {
                ShowSummary = false;
                AiSummary = null;
            }
        });
    }

    private async Task LoadAsync()
    {
        await RunSafeAsync(async () =>
        {
            Topic = await _topics.GetWithQuestionsAsync(_topicId);
            OnTopicLoaded(); // отмечаем топик прочитанным (ViewModelExtensions_Progress.cs)
        });
    }

    private async Task GenerateSummaryAsync()
    {
        if (Topic is null) return;
        ShowSummary = false;
        AiSummary = null;
        await RunSafeAsync(async () =>
        {
            ShowSummary = true;
            AiSummary = "Генерирую конспект…";
            var result = await _ai.GenerateSummaryAsync(Topic.Title, Topic.Content);
            // Only update if we weren't cancelled
            if (!string.IsNullOrEmpty(result))
                AiSummary = result;
            else
            {
                ShowSummary = false;
                AiSummary = null;
            }
        });
        // If error occurred, hide the panel
        if (HasError || AiSummary == "Генерирую конспект…")
        {
            ShowSummary = false;
            AiSummary = null;
        }
    }

    private async Task SendChatAsync()
    {
        var msg = ChatInput.Trim();
        if (string.IsNullOrEmpty(msg)) return;
        ChatInput = string.Empty;

        ChatMessages.Add(new ChatMessage("user", msg));
        ChatMessages.Add(new ChatMessage("assistant", "…"));

        await RunSafeAsync(async () =>
        {
            var ctx = Topic?.Content.Length > 500 ? Topic.Content[..500] : Topic?.Content;
            var answer = await _ai.AnswerQuestionAsync(msg, ctx);
            if (ChatMessages.Count > 0 && ChatMessages[^1].Role == "assistant")
                ChatMessages[^1] = new ChatMessage("assistant", answer);
        });
    }
}

public record ChatMessage(string Role, string Text, string? ModeLabel = null);

// ─── Test ViewModel ───────────────────────────────────────────────────────────

public partial class TestViewModel : BaseViewModel, IDisposable
{
    private readonly ITestService _testSvc;
    private readonly ITopicRepository _topics;
    private readonly INavigationService _nav;
    private readonly ICurrentUserService _currentUser;
    private readonly int _topicId;

    private GamificationViewModel? _gamVm;
    public void SetGamification(GamificationViewModel gam) => _gamVm = gam;

    private TestSession? _session;
    private int _currentIndex;

    public ObservableCollection<QuestionViewModel> Questions { get; } = new();

    private QuestionViewModel? _currentQuestion;
    public QuestionViewModel? CurrentQuestion { get => _currentQuestion; set => SetProperty(ref _currentQuestion, value); }

    private TestResult? _result;
    public TestResult? Result { get => _result; set => SetProperty(ref _result, value); }

    public bool IsNotStarted => !IsCompleted && _session is null;
    public bool IsCompleted => Result is not null;
    public bool IsInProgress => !IsCompleted && _session is not null;

    private int _timeElapsed;
    public int TimeElapsed { get => _timeElapsed; set => SetProperty(ref _timeElapsed, value); }

    private System.Timers.Timer? _timer;

    public int CurrentIndex => _currentIndex + 1;
    public int TotalCount => Questions.Count;

    // Pre-loaded question count shown on start screen before test begins
    private int _totalQuestions;
    public int TotalQuestions { get => _totalQuestions; private set => SetProperty(ref _totalQuestions, value); }

    public AsyncRelayCommand StartCommand { get; }
    public RelayCommand NextCommand { get; }
    public RelayCommand PreviousCommand { get; }
    public AsyncRelayCommand SubmitCommand { get; }
    public AsyncRelayCommand LoadCommand { get; }

    public TestViewModel(ITestService testSvc, ITopicRepository topics, INavigationService nav, ICurrentUserService currentUser, int topicId)
    {
        _testSvc = testSvc;
        _topics = topics;
        _nav = nav;
        _currentUser = currentUser;
        _topicId = topicId;

        LoadCommand = new AsyncRelayCommand(LoadQuestionCountAsync);
        StartCommand = new AsyncRelayCommand(StartAsync);
        NextCommand = new RelayCommand(Next, () => _currentIndex < Questions.Count - 1);
        PreviousCommand = new RelayCommand(Prev, () => _currentIndex > 0);
        SubmitCommand = new AsyncRelayCommand(SubmitAsync, () => IsInProgress);
        BackCommand = new RelayCommand(() => { Dispose(); _nav.GoBack(); });
    }

    private async Task LoadQuestionCountAsync()
    {
        await RunSafeAsync(async () =>
        {
            var topic = await _topics.GetWithQuestionsAsync(_topicId);
            TotalQuestions = topic?.Questions?.Count ?? 0;
        });
    }

    private async Task StartAsync()
    {
        // Reset previous result and timer so "Пройти ещё раз" works correctly
        _timer?.Stop();
        _timer?.Dispose();
        _timer = null;
        Result = null;
        TimeElapsed = 0;
        QuestionResults.Clear();

        await RunSafeAsync(async () =>
        {
            _session = await _testSvc.StartSessionAsync(_topicId, _currentUser.CurrentUserId);
            Questions.Clear();
            foreach (var q in _session.Questions)
                Questions.Add(new QuestionViewModel(q));

            _currentIndex = 0;
            CurrentQuestion = Questions.FirstOrDefault();
            OnPropertyChanged(nameof(TotalCount));
            OnPropertyChanged(nameof(CurrentIndex));
            OnPropertyChanged(nameof(IsNotStarted));
            OnPropertyChanged(nameof(IsCompleted));
            OnPropertyChanged(nameof(IsInProgress));
            OnPropertyChanged(nameof(CorrectCount));
            OnPropertyChanged(nameof(WrongCount));
            SubmitCommand.RaiseCanExecuteChanged();
            NextCommand.RaiseCanExecuteChanged();
            PreviousCommand.RaiseCanExecuteChanged();

            var dispatcher = Dispatcher.CurrentDispatcher;
            _timer = new System.Timers.Timer(1000);
            _timer.Elapsed += (_, _) =>
            {
                // Dispatcher может быть уже завершён если пользователь ушёл
                // со страницы теста до окончания — перехватываем тихо.
                if (dispatcher.HasShutdownStarted) { _timer?.Stop(); return; }
                try { dispatcher.Invoke(() => TimeElapsed++); }
                catch (TaskCanceledException) { _timer?.Stop(); }
                catch (System.OperationCanceledException) { _timer?.Stop(); }
            };
            _timer.Start();
        });
    }

    private void Next()
    {
        if (_currentIndex < Questions.Count - 1)
        {
            _currentIndex++;
            CurrentQuestion = Questions[_currentIndex];
            OnPropertyChanged(nameof(CurrentIndex));
        }
    }

    private void Prev()
    {
        if (_currentIndex > 0)
        {
            _currentIndex--;
            CurrentQuestion = Questions[_currentIndex];
            OnPropertyChanged(nameof(CurrentIndex));
        }
    }

    // ── Result display helpers ────────────────────────────────────────────────

    public ObservableCollection<QuestionResultItem> QuestionResults { get; } = new();

    public int CorrectCount => Result?.UserAnswers.Count(ua => ua.IsCorrect) ?? 0;
    public int WrongCount   => Result?.UserAnswers.Count(ua => !ua.IsCorrect) ?? 0;

    public RelayCommand BackCommand { get; }

    public void Dispose()
    {
        var t = _timer;
        _timer = null;      // обнуляем до Stop чтобы Elapsed не дёрнулся повторно
        t?.Stop();
        t?.Dispose();
    }

    private async Task SubmitAsync()
    {
        if (_session is null) return;
        _timer?.Stop();
        _timer?.Dispose();
        _timer = null;

        await RunSafeAsync(async () =>
        {
            if (_session is null) return; // double-check inside safe context
            var answers = Questions.ToDictionary(
                q => q.Question.Id,
                q => q.SelectedAnswerIds.ToList());

            Result = await _testSvc.SubmitAnswersAsync(_session, answers);

            // Build rich result items for the UI
            QuestionResults.Clear();
            foreach (var ua in Result.UserAnswers)
            {
                var qvm = Questions.FirstOrDefault(q => q.Question.Id == ua.QuestionId);
                var question = ua.Question ?? qvm?.Question;
                if (question is null) continue;

                // Resolve "your answer" text — take selected IDs from the in-memory
                // QuestionViewModel (qvm) to avoid relying on EF-loaded Selections.
                var selectedIds = qvm?.SelectedAnswerIds.ToHashSet()
                    ?? ua.Selections.Select(s => s.AnswerId).ToHashSet();

                var yourText = question.Answers
                    .Where(a => selectedIds.Contains(a.Id))
                    .Select(a => a.Text)
                    .ToList();

                var correctText = question.Answers
                    .Where(a => a.IsCorrect)
                    .Select(a => a.Text)
                    .ToList();

                QuestionResults.Add(new QuestionResultItem(
                    QuestionText:  question.Text,
                    IsCorrect:     ua.IsCorrect,
                    YourAnswerText:   yourText.Count > 0 ? string.Join(", ", yourText) : "— не отвечено —",
                    CorrectAnswerText: string.Join(", ", correctText),
                    Explanation:   question.Explanation));
            }

            OnPropertyChanged(nameof(IsNotStarted));
            OnPropertyChanged(nameof(IsCompleted));
            OnPropertyChanged(nameof(IsInProgress));
            OnPropertyChanged(nameof(CorrectCount));
            OnPropertyChanged(nameof(WrongCount));

            // ── Геймификация ────────────────────────────────────────────────────
            if (_gamVm is not null && Result is not null)
            {
                var reason = Result.Percentage >= 90 ? "test_ace" : "test_passed";
                await _gamVm.TrackEventAsync(reason,
                    (await _topics.GetByIdAsync(_topicId))?.Title);
            }
        });
    }
}

/// <summary>Display model for a single question in the results breakdown.</summary>
public record QuestionResultItem(
    string QuestionText,
    bool IsCorrect,
    string YourAnswerText,
    string CorrectAnswerText,
    string? Explanation);

// ─── Question / Answer ViewModels ─────────────────────────────────────────────

public partial class QuestionViewModel : BaseViewModel
{
    public Question Question { get; }
    public ObservableCollection<AnswerViewModel> Answers { get; }
    public List<int> SelectedAnswerIds { get; } = new();

    public QuestionViewModel(Question q)
    {
        Question = q;
        Answers = new ObservableCollection<AnswerViewModel>(
            q.Answers.Select(a => new AnswerViewModel(a, this)));
    }

    public void ToggleAnswer(int answerId)
    {
        if (Question.Type == QuestionType.SingleChoice)
        {
            SelectedAnswerIds.Clear();
            SelectedAnswerIds.Add(answerId);
            foreach (var a in Answers) a.IsSelected = a.Answer.Id == answerId;
        }
        else
        {
            if (SelectedAnswerIds.Contains(answerId))
            {
                SelectedAnswerIds.Remove(answerId);
                Answers.First(a => a.Answer.Id == answerId).IsSelected = false;
            }
            else
            {
                SelectedAnswerIds.Add(answerId);
                Answers.First(a => a.Answer.Id == answerId).IsSelected = true;
            }
        }
    }
}

public class AnswerViewModel : BaseViewModel
{
    public Answer Answer { get; }
    private readonly QuestionViewModel _parent;

    private bool _isSelected;
    public bool IsSelected { get => _isSelected; set => SetProperty(ref _isSelected, value); }

    public RelayCommand SelectCommand { get; }

    public AnswerViewModel(Answer a, QuestionViewModel parent)
    {
        Answer = a;
        _parent = parent;
        SelectCommand = new RelayCommand(() => _parent.ToggleAnswer(Answer.Id));
    }
}

// ─── AI Tutor ViewModel ───────────────────────────────────────────────────────

public partial class AiTutorViewModel : BaseViewModel
{
    private readonly IAiService _ai;

    public ObservableCollection<ChatMessage> Messages { get; } = new();

    private string _input = string.Empty;
    public string Input
    {
        get => _input;
        set
        {
            SetProperty(ref _input, value);
            SendCommand.RaiseCanExecuteChanged();
        }
    }

    // ── Pending mode input (тема для режимных команд) ────────────────────────
    private string _modeTopicInput = string.Empty;
    public string ModeTopicInput
    {
        get => _modeTopicInput;
        set
        {
            SetProperty(ref _modeTopicInput, value);
            RunModeCommand?.RaiseCanExecuteChanged();
        }
    }

    private bool _isModePopupOpen;
    public bool IsModePopupOpen
    {
        get => _isModePopupOpen;
        set => SetProperty(ref _isModePopupOpen, value);
    }

    private string _pendingModeLabel = string.Empty;
    private string _pendingModePromptTemplate = string.Empty;

    public IAsyncCommand SendCommand { get; }
    public RelayCommand ClearChatCommand { get; }

    private static readonly string WelcomeMessage =
        "Привет! Я ИИ-ассистент методического пособия. Выберите режим или задайте вопрос напрямую.";

    public AiTutorViewModel(IAiService ai)
    {
        _ai = ai;
        SendCommand = new AsyncRelayCommand(SendAsync, () => !string.IsNullOrWhiteSpace(Input) && !IsBusy);

        QuickPromptCommand = new RelayCommand<string>(prompt =>
        {
            if (!string.IsNullOrEmpty(prompt))
            {
                Input = prompt;
                if (SendCommand.CanExecute(null))
                    SendCommand.Execute(null);
            }
        });

        // Открывает попап с вводом темы; параметр — "explain|summary|test"
        OpenModeCommand = new RelayCommand<string>(mode =>
        {
            (_pendingModeLabel, _pendingModePromptTemplate) = mode switch
            {
                "explain"  => ("📖 Объясни тему",      "Объясни тему «{0}» подробно, простым языком, с примерами."),
                "summary"  => ("📝 Краткий конспект",  "Составь краткий конспект по теме «{0}»: ключевые понятия, формулы, выводы."),
                "test"     => ("🧪 Подготовка к тесту","Подготовь меня к тесту по теме «{0}»: дай 5–7 вопросов с ответами и советы."),
                _          => ("❓ Вопрос",             "{0}")
            };
            ModeTopicInput = string.Empty;
            IsModePopupOpen = true;
        });

        RunModeCommand = new AsyncRelayCommand(RunModeAsync,
            () => !string.IsNullOrWhiteSpace(ModeTopicInput) && !IsBusy);

        CancelModeCommand = new RelayCommand(() => IsModePopupOpen = false);

        ClearChatCommand = new RelayCommand(ClearChat);
        Messages.Add(new ChatMessage("assistant", WelcomeMessage));
    }

    private void ClearChat()
    {
        Messages.Clear();
        Messages.Add(new ChatMessage("assistant", WelcomeMessage));
    }

    private async Task RunModeAsync()
    {
        var topic = ModeTopicInput.Trim();
        if (string.IsNullOrEmpty(topic)) return;

        var prompt = string.Format(_pendingModePromptTemplate, topic);
        var label  = _pendingModeLabel;

        IsModePopupOpen = false;
        ModeTopicInput  = string.Empty;

        Messages.Add(new ChatMessage("user", prompt, label));
        await ExecuteAiRequestAsync();
    }

    private async Task SendAsync()
    {
        var text = Input.Trim();
        if (string.IsNullOrEmpty(text)) return;
        Input = string.Empty;

        Messages.Add(new ChatMessage("user", text));
        await ExecuteAiRequestAsync();
    }

    private async Task ExecuteAiRequestAsync()
    {
        Messages.Add(new ChatMessage("assistant", "…"));
        IsBusy = true;
        SendCommand.RaiseCanExecuteChanged();

        try
        {
            var history = Messages
                .Take(Messages.Count - 1)
                .Where(m => m.Text != WelcomeMessage)
                .Select(m => (m.Role, m.Text))
                .ToList();

            var answer = await _ai.AnswerWithHistoryAsync(history);
            if (Messages.Count > 0 && Messages[^1].Role == "assistant")
                Messages[^1] = new ChatMessage("assistant", answer);
        }
        catch (Exception ex)
        {
            if (Messages.Count > 0)
                Messages[^1] = new ChatMessage("assistant", $"Ошибка: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
            SendCommand.RaiseCanExecuteChanged();
        }
    }
}

// ─── History ViewModel ────────────────────────────────────────────────────────

public partial class HistoryViewModel : BaseViewModel
{
    private readonly ITestService _testSvc;
    private readonly ITestResultRepository _resultRepo;
    private readonly ICurrentUserService _currentUser;

    public ObservableCollection<TestResult> Results { get; } = new();
    public AsyncRelayCommand LoadCommand { get; }
    public AsyncRelayCommand ClearHistoryCommand { get; }
    public AsyncRelayCommand ExportWordCommand { get; }
    public AsyncRelayCommand ExportExcelCommand { get; }
    public AsyncRelayCommand ExportPdfCommand { get; }

    private string _exportStatus = string.Empty;
    public string ExportStatus
    {
        get => _exportStatus;
        set
        {
            if (SetProperty(ref _exportStatus, value))
                OnPropertyChanged(nameof(HasExportStatus));
        }
    }

    public HistoryViewModel(ITestService testSvc, ITestResultRepository resultRepo, ICurrentUserService currentUser)
    {
        _testSvc     = testSvc;
        _resultRepo  = resultRepo;
        _currentUser = currentUser;
        LoadCommand         = new AsyncRelayCommand(LoadAsync);
        ClearHistoryCommand = new AsyncRelayCommand(ClearHistoryAsync, () => Results.Count > 0);
        ExportWordCommand   = new AsyncRelayCommand(ExportWordAsync,   () => Results.Count > 0);
        ExportExcelCommand  = new AsyncRelayCommand(ExportExcelAsync,  () => Results.Count > 0);
        ExportPdfCommand    = new AsyncRelayCommand(ExportPdfAsync,    () => Results.Count > 0);
    }

    private async Task LoadAsync()
    {
        await RunSafeAsync(async () =>
        {
            var data = await _testSvc.GetHistoryAsync(_currentUser.CurrentUserId);
            Results.Clear();
            foreach (var r in data) Results.Add(r);
            RefreshStats();
        });
    }

    /// <summary>Удаляет историю из БД и очищает список в памяти.</summary>
    private async Task ClearHistoryAsync()
    {
        // Запрашиваем подтверждение через View (если подписано)
        if (ConfirmClearRequested is not null && !ConfirmClearRequested())
            return;

        await RunSafeAsync(async () =>
        {
            await _resultRepo.DeleteByUserAsync(_currentUser.CurrentUserId);
            Results.Clear();
            RefreshStats();
        });
    }

    // ── Экспорт ────────────────────────────────────────────────────────────────

    private string GetDownloadsPath(string fileName)
    {
        var downloads = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "Downloads");
        Directory.CreateDirectory(downloads);
        return Path.Combine(downloads, fileName);
    }

    private async Task ShowStatusAsync(string message)
    {
        ExportStatus = message;
        await Task.Delay(4000);
        if (ExportStatus == message) ExportStatus = string.Empty;
    }

    private void OpenFile(string path)
    {
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName        = path,
                UseShellExecute = true
            });
        }
        catch { /* ignore — файл сохранён, просто не открылся */ }
    }

    private async Task ExportWordAsync()
    {
        await RunSafeAsync(async () =>
        {
            var stamp    = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            var filePath = GetDownloadsPath($"история_тестов_{stamp}.docx");

            // Строим body документа
            var body = new System.Text.StringBuilder();

            // Заголовок
            body.Append("<w:p><w:pPr><w:pStyle w:val=\"Heading1\"/></w:pPr>" +
                        $"<w:r><w:t>История тестирования</w:t></w:r></w:p>");

            // Подзаголовок
            var avg = Results.Count > 0 ? Results.Average(r => r.Percentage) : 0;
            body.Append($"<w:p><w:r><w:rPr><w:color w:val=\"666666\"/><w:sz w:val=\"20\"/></w:rPr>" +
                        $"<w:t>Экспортировано: {DateTime.Now:dd.MM.yyyy HH:mm}  |  " +
                        $"Попыток: {Results.Count}  |  Средний балл: {avg:F1}%</w:t></w:r></w:p>");
            body.Append("<w:p/>");

            // Таблица
            body.Append("<w:tbl>");
            body.Append("<w:tblPr><w:tblStyle w:val=\"TableGrid\"/><w:tblW w:w=\"9360\" w:type=\"dxa\"/>" +
                        "<w:tblBorders>" +
                        "<w:top w:val=\"single\" w:sz=\"4\" w:color=\"AAAAAA\"/>" +
                        "<w:left w:val=\"single\" w:sz=\"4\" w:color=\"AAAAAA\"/>" +
                        "<w:bottom w:val=\"single\" w:sz=\"4\" w:color=\"AAAAAA\"/>" +
                        "<w:right w:val=\"single\" w:sz=\"4\" w:color=\"AAAAAA\"/>" +
                        "<w:insideH w:val=\"single\" w:sz=\"4\" w:color=\"AAAAAA\"/>" +
                        "<w:insideV w:val=\"single\" w:sz=\"4\" w:color=\"AAAAAA\"/>" +
                        "</w:tblBorders></w:tblPr>");

            // Ширины колонок
            var colWidths = new[] { 1600, 3000, 900, 700, 1500, 900 };
            var headers   = new[] { "Дата", "Тема", "Баллы", "%", "Результат", "Время" };

            // Заголовочная строка
            body.Append("<w:tr>");
            for (int i = 0; i < headers.Length; i++)
            {
                body.Append($"<w:tc><w:tcPr><w:tcW w:w=\"{colWidths[i]}\" w:type=\"dxa\"/>" +
                            "<w:shd w:val=\"clear\" w:color=\"auto\" w:fill=\"6C63FF\"/></w:tcPr>" +
                            "<w:p><w:r><w:rPr><w:b/><w:color w:val=\"FFFFFF\"/><w:sz w:val=\"18\"/></w:rPr>" +
                            $"<w:t>{XmlEncode(headers[i])}</w:t></w:r></w:p></w:tc>");
            }
            body.Append("</w:tr>");

            // Строки данных
            foreach (var r in Results)
            {
                var dur    = $"{r.DurationSeconds / 60:D2}:{r.DurationSeconds % 60:D2}";
                var result = r.IsPassed ? "Зачёт" : "Не зачтено";
                var color  = r.IsPassed ? "008000" : "CC0000";
                var fill   = r.IsPassed ? "F0FFF0" : "FFF0F0";
                var vals   = new[]
                {
                    r.CompletedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm"),
                    r.Topic?.Title ?? $"Тема #{r.TopicId}",
                    $"{r.Score}/{r.MaxScore}",
                    $"{r.Percentage:F1}%",
                    result,
                    dur
                };
                body.Append("<w:tr>");
                for (int i = 0; i < vals.Length; i++)
                {
                    var cellColor = (i == 4) ? color : "000000";
                    body.Append($"<w:tc><w:tcPr><w:tcW w:w=\"{colWidths[i]}\" w:type=\"dxa\"/>" +
                                $"<w:shd w:val=\"clear\" w:color=\"auto\" w:fill=\"{(i == 4 ? fill : "FFFFFF")}\"/></w:tcPr>" +
                                $"<w:p><w:r><w:rPr><w:color w:val=\"{cellColor}\"/><w:sz w:val=\"18\"/></w:rPr>" +
                                $"<w:t>{XmlEncode(vals[i])}</w:t></w:r></w:p></w:tc>");
                }
                body.Append("</w:tr>");
            }
            body.Append("</w:tbl>");

            // document.xml
            var docXml =
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<w:document xmlns:wpc=\"http://schemas.microsoft.com/office/word/2010/wordprocessingCanvas\" " +
                "xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\" " +
                "xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">" +
                $"<w:body>{body}</w:body></w:document>";

            // styles.xml — минимальный набор стилей
            const string stylesXml =
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<w:styles xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\">" +
                "<w:style w:type=\"paragraph\" w:styleId=\"Heading1\">" +
                "<w:name w:val=\"heading 1\"/>" +
                "<w:rPr><w:b/><w:sz w:val=\"32\"/><w:color w:val=\"1a1a2e\"/></w:rPr></w:style>" +
                "<w:style w:type=\"table\" w:styleId=\"TableGrid\">" +
                "<w:name w:val=\"Table Grid\"/></w:style>" +
                "</w:styles>";

            // [Content_Types].xml
            const string contentTypes =
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
                "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
                "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
                "<Override PartName=\"/word/document.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml\"/>" +
                "<Override PartName=\"/word/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.styles+xml\"/>" +
                "</Types>";

            // _rels/.rels
            const string rootRels =
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"word/document.xml\"/>" +
                "</Relationships>";

            // word/_rels/document.xml.rels
            const string wordRels =
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/>" +
                "</Relationships>";

            // Собираем ZIP (DOCX = ZIP)
            using (var zipStream = new FileStream(filePath, FileMode.Create))
            using (var archive   = new System.IO.Compression.ZipArchive(zipStream, System.IO.Compression.ZipArchiveMode.Create))
            {
                void AddEntry(string name, string content)
                {
                    var entry = archive.CreateEntry(name, System.IO.Compression.CompressionLevel.Optimal);
                    using var s = entry.Open();
                    var bytes = System.Text.Encoding.UTF8.GetBytes(content);
                    s.Write(bytes, 0, bytes.Length);
                }
                AddEntry("[Content_Types].xml",          contentTypes);
                AddEntry("_rels/.rels",                  rootRels);
                AddEntry("word/document.xml",            docXml);
                AddEntry("word/styles.xml",              stylesXml);
                AddEntry("word/_rels/document.xml.rels", wordRels);
            }

            OpenFile(filePath);
            _ = ShowStatusAsync($"✅ Word сохранён: {Path.GetFileName(filePath)}");
        });
    }

    private async Task ExportExcelAsync()
    {
        await RunSafeAsync(async () =>
        {
            var stamp    = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            // XML Spreadsheet 2003 корректно открывается с расширением .xls
            var filePath = GetDownloadsPath($"история_тестов_{stamp}.xls");

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
            sb.AppendLine("<?mso-application progid=\"Excel.Sheet\"?>");
            sb.AppendLine("<Workbook xmlns=\"urn:schemas-microsoft-com:office:spreadsheet\"");
            sb.AppendLine(" xmlns:ss=\"urn:schemas-microsoft-com:office:spreadsheet\"");
            sb.AppendLine(" xmlns:x=\"urn:schemas-microsoft-com:office:excel\">");
            sb.AppendLine("<Styles>");
            sb.AppendLine("<Style ss:ID=\"s0\"><Alignment ss:Horizontal=\"Left\"/></Style>");
            sb.AppendLine("<Style ss:ID=\"sH\"><Alignment ss:Horizontal=\"Left\"/>" +
                          "<Font ss:Bold=\"1\" ss:Color=\"#FFFFFF\"/>" +
                          "<Interior ss:Color=\"#6C63FF\" ss:Pattern=\"Solid\"/></Style>");
            sb.AppendLine("<Style ss:ID=\"sP\"><Font ss:Color=\"#008000\"/></Style>");
            sb.AppendLine("<Style ss:ID=\"sF\"><Font ss:Color=\"#CC0000\"/></Style>");
            sb.AppendLine("</Styles>");
            sb.AppendLine("<Worksheet ss:Name=\"История тестов\">");
            sb.AppendLine("<Table ss:DefaultColumnWidth=\"80\">");
            sb.AppendLine("<Column ss:Width=\"95\"/><Column ss:Width=\"180\"/>" +
                          "<Column ss:Width=\"55\"/><Column ss:Width=\"45\"/>" +
                          "<Column ss:Width=\"80\"/><Column ss:Width=\"55\"/><Column ss:Width=\"65\"/>");

            // Заголовок
            sb.AppendLine("<Row>");
            foreach (var h in new[] { "Дата", "Тема", "Баллы", "Максимум", "Процент", "Результат", "Время (сек)" })
                sb.AppendLine($"  <Cell ss:StyleID=\"sH\"><Data ss:Type=\"String\">{XmlEncode(h)}</Data></Cell>");
            sb.AppendLine("</Row>");

            // Данные
            foreach (var r in Results)
            {
                var styleId = r.IsPassed ? "sP" : "sF";
                sb.AppendLine("<Row>");
                sb.AppendLine($"  <Cell ss:StyleID=\"s0\"><Data ss:Type=\"String\">{r.CompletedAt.ToLocalTime():dd.MM.yyyy HH:mm}</Data></Cell>");
                sb.AppendLine($"  <Cell ss:StyleID=\"s0\"><Data ss:Type=\"String\">{XmlEncode(r.Topic?.Title ?? $"Тема #{r.TopicId}")}</Data></Cell>");
                sb.AppendLine($"  <Cell ss:StyleID=\"s0\"><Data ss:Type=\"Number\">{r.Score}</Data></Cell>");
                sb.AppendLine($"  <Cell ss:StyleID=\"s0\"><Data ss:Type=\"Number\">{r.MaxScore}</Data></Cell>");
                sb.AppendLine($"  <Cell ss:StyleID=\"s0\"><Data ss:Type=\"Number\">{r.Percentage:F1}</Data></Cell>");
                sb.AppendLine($"  <Cell ss:StyleID=\"{styleId}\"><Data ss:Type=\"String\">{(r.IsPassed ? "Зачёт" : "Не зачтено")}</Data></Cell>");
                sb.AppendLine($"  <Cell ss:StyleID=\"s0\"><Data ss:Type=\"Number\">{r.DurationSeconds}</Data></Cell>");
                sb.AppendLine("</Row>");
            }
            sb.AppendLine("</Table></Worksheet></Workbook>");

            await File.WriteAllTextAsync(filePath, sb.ToString(), System.Text.Encoding.UTF8);
            OpenFile(filePath);
            _ = ShowStatusAsync($"✅ Excel сохранён: {Path.GetFileName(filePath)}");
        });
    }

    private async Task ExportPdfAsync()
    {
        await RunSafeAsync(async () =>
        {
            var stamp    = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            var filePath = GetDownloadsPath($"история_тестов_{stamp}.pdf");

            // Генерируем стандартный PDF вручную (без сторонних библиотек)
            using var fs  = new FileStream(filePath, FileMode.Create);
            using var pdf = new SimplePdfWriter(fs);

            pdf.BeginDocument();
            pdf.AddTitle("История тестирования");
            pdf.AddSubtitle($"Экспортировано: {DateTime.Now:dd.MM.yyyy HH:mm}   Попыток: {Results.Count}   Средний балл: {(Results.Count > 0 ? Results.Average(r => r.Percentage) : 0):F1}%");
            pdf.AddBlankLine();

            // Table header
            pdf.AddTableHeader(new[] { "Дата", "Tema", "Balll/Maks", "%", "Rezultat", "Vremya" });
            foreach (var r in Results)
            {
                var dur = $"{r.DurationSeconds / 60:D2}:{r.DurationSeconds % 60:D2}";
                pdf.AddTableRow(new[]
                {
                    r.CompletedAt.ToLocalTime().ToString("dd.MM.yy HH:mm"),
                    Transliterate(r.Topic?.Title ?? $"Tema #{r.TopicId}"),
                    $"{r.Score}/{r.MaxScore}",
                    $"{r.Percentage:F1}%",
                    r.IsPassed ? "Zachet" : "Ne zachteno",
                    dur
                }, r.IsPassed);
            }

            pdf.EndDocument();
            OpenFile(filePath);
            _ = ShowStatusAsync($"✅ PDF сохранён: {Path.GetFileName(filePath)}");
        });
    }

    private static string XmlEncode(string s)
        => s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");

    private static string Transliterate(string s)
    {
        // Базовая транслитерация для PDF (стандартный шрифт не поддерживает кириллицу)
        var map = new Dictionary<char, string>
        {
            ['а']="a",['б']="b",['в']="v",['г']="g",['д']="d",['е']="e",['ё']="yo",
            ['ж']="zh",['з']="z",['и']="i",['й']="j",['к']="k",['л']="l",['м']="m",
            ['н']="n",['о']="o",['п']="p",['р']="r",['с']="s",['т']="t",['у']="u",
            ['ф']="f",['х']="kh",['ц']="ts",['ч']="ch",['ш']="sh",['щ']="shch",
            ['ъ']="",['ы']="y",['ь']="",['э']="e",['ю']="yu",['я']="ya",
            ['А']="A",['Б']="B",['В']="V",['Г']="G",['Д']="D",['Е']="E",['Ё']="Yo",
            ['Ж']="Zh",['З']="Z",['И']="I",['Й']="J",['К']="K",['Л']="L",['М']="M",
            ['Н']="N",['О']="O",['П']="P",['Р']="R",['С']="S",['Т']="T",['У']="U",
            ['Ф']="F",['Х']="Kh",['Ц']="Ts",['Ч']="Ch",['Ш']="Sh",['Щ']="Shch",
            ['Ъ']="",['Ы']="Y",['Ь']="",['Э']="E",['Ю']="Yu",['Я']="Ya"
        };
        var sb = new System.Text.StringBuilder();
        foreach (var c in s)
            sb.Append(map.TryGetValue(c, out var t) ? t : c.ToString());
        return sb.ToString();
    }
}

// ─── SimplePdfWriter ──────────────────────────────────────────────────────────
// Минимальный PDF-генератор без сторонних библиотек.
// Использует только стандартный шрифт Helvetica (латиница + ASCII).
internal sealed class SimplePdfWriter : IDisposable
{
    private readonly Stream _stream;
    private readonly List<long> _offsets = new();
    private readonly List<string> _pageStreams = new();
    private readonly System.Text.StringBuilder _currentPage = new();
    private float _y = 750f;
    private const float PageHeight = 842f;
    private const float Margin     = 50f;
    private const float LineH      = 14f;

    public SimplePdfWriter(Stream stream) => _stream = stream;

    public void BeginDocument() { /* PDF header is written in EndDocument after stream is reset */ }

    public void AddTitle(string text)
    {
        _currentPage.AppendLine($"BT /F1 16 Tf {Margin} {_y} Td ({Escape(text)}) Tj ET");
        _y -= 24;
    }
    public void AddSubtitle(string text)
    {
        _currentPage.AppendLine($"BT /F1 9 Tf {Margin} {_y} Td ({Escape(text)}) Tj ET");
        _y -= 16;
    }
    public void AddBlankLine() => _y -= LineH;

    public void AddTableHeader(string[] cols)
    {
        _currentPage.AppendLine($"0.42 0.39 1 rg");
        _currentPage.AppendLine($"{Margin} {_y - 2} {495} {LineH + 4} re f");
        _currentPage.AppendLine($"1 1 1 rg");
        float x = Margin + 3;
        float[] widths = { 75, 120, 50, 35, 70, 50 };
        for (int i = 0; i < cols.Length && i < widths.Length; i++)
        {
            _currentPage.AppendLine($"BT /F1 8 Tf {x} {_y} Td ({Escape(cols[i])}) Tj ET");
            x += widths[i];
        }
        _currentPage.AppendLine($"0 0 0 rg");
        _y -= LineH + 4;
    }

    public void AddTableRow(string[] cols, bool passed)
    {
        if (_y < Margin + 20) { FlushPage(); _y = PageHeight - Margin; }
        if (!passed)
            _currentPage.AppendLine($"1 0.9 0.9 rg {Margin} {_y - 2} 495 {LineH} re f 0 0 0 rg");
        float x = Margin + 3;
        float[] widths = { 75, 120, 50, 35, 70, 50 };
        for (int i = 0; i < cols.Length && i < widths.Length; i++)
        {
            _currentPage.AppendLine($"BT /F1 7 Tf {x} {_y} Td ({Escape(cols[i])}) Tj ET");
            x += widths[i];
        }
        _currentPage.AppendLine($"0.8 0.8 0.8 rg {Margin} {_y - 2} 495 0.5 re f 0 0 0 rg");
        _y -= LineH;
    }

    private void FlushPage()
    {
        _pageStreams.Add(_currentPage.ToString());
        _currentPage.Clear();
    }

    public void EndDocument()
    {
        FlushPage();

        // Reset stream and write everything from scratch
        _stream.SetLength(0);
        _stream.Position = 0;
        var w = new System.IO.StreamWriter(_stream, System.Text.Encoding.Latin1, leaveOpen: true);

        var all = new List<long>();
        long pos() => _stream.Position;

        w.Write("%PDF-1.4\n"); w.Flush();

        // Font obj = 1
        all.Add(pos());
        w.Write("1 0 obj\n<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>\nendobj\n"); w.Flush();

        // page streams
        var psOffsets = new List<long>();
        var psIds = new List<int>();
        int sid = 3;
        foreach (var ps in _pageStreams)
        {
            psOffsets.Add(pos());
            psIds.Add(sid);
            var b = System.Text.Encoding.Latin1.GetBytes(ps);
            w.Write($"{sid} 0 obj\n<< /Length {b.Length} >>\nstream\n"); w.Flush();
            _stream.Write(b, 0, b.Length);
            w.Write("\nendstream\nendobj\n"); w.Flush();
            sid++;
        }

        // page objects
        var pageIds = new List<int>();
        foreach (var (ps2, i) in _pageStreams.Select((p, i) => (p, i)))
        {
            pageIds.Add(sid);
            all.Add(pos());
            w.Write($"{sid} 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842]" +
                    $" /Contents {psIds[i]} 0 R /Resources << /Font << /F1 1 0 R >> >> >>\nendobj\n"); w.Flush();
            sid++;
        }

        // pages obj = 2
        all.Insert(1, pos());
        var kids = string.Join(" ", pageIds.Select(id => $"{id} 0 R"));
        w.Write($"2 0 obj\n<< /Type /Pages /Kids [{kids}] /Count {pageIds.Count} >>\nendobj\n"); w.Flush();

        // catalog obj
        int catId = sid;
        all.Add(pos());
        w.Write($"{catId} 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n"); w.Flush();

        // Fix: re-build xref
        long xrefPos = _stream.Position;
        int total = all.Count + psOffsets.Count + 1; // +1 for obj 0
        w.Write($"xref\n0 {total + 1}\n");
        w.Write("0000000000 65535 f \n");
        // obj1 offset
        w.Write($"{all[0]:D10} 00000 n \n");
        // page stream objs (starting at id 3)
        foreach (var o in psOffsets) w.Write($"{o:D10} 00000 n \n");
        // page objs
        foreach (var o in all.Skip(2).Take(pageIds.Count)) w.Write($"{o:D10} 00000 n \n");
        // pages obj (id 2)
        w.Write($"{all[1]:D10} 00000 n \n");
        // catalog
        w.Write($"{all.Last():D10} 00000 n \n");
        w.Write($"trailer\n<< /Size {total + 1} /Root {catId} 0 R >>\nstartxref\n{xrefPos}\n%%EOF\n");
        w.Flush();
    }

    private static string Escape(string s)
        => s.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");

    public void Dispose() => _stream.Dispose();
}

// ─── TestsViewModel ───────────────────────────────────────────────────────────

/// <summary>
/// Экран раздела "Тесты" — список всех тем с тестами, сгруппированных по модулям.
/// Нажатие "Начать тест" переходит на TestView.
/// </summary>
public class TestsViewModel : BaseViewModel
{
    private readonly ITopicRepository _topics;
    private readonly INavigationService _nav;
    private readonly Func<int, TestViewModel> _testVmFactory;

    public ObservableCollection<ModuleTestGroup> Groups { get; } = new();

    public AsyncRelayCommand LoadCommand { get; }
    public RelayCommand<Topic> StartTestCommand { get; }

    public bool IsEmpty => Groups.Count == 0 && !IsBusy;

    public TestsViewModel(
        ITopicRepository topics,
        INavigationService nav,
        Func<int, TestViewModel> testVmFactory)
    {
        _topics = topics;
        _nav = nav;
        _testVmFactory = testVmFactory;

        LoadCommand = new AsyncRelayCommand(LoadAsync);
        StartTestCommand = new RelayCommand<Topic>(topic =>
        {
            if (topic is null) return;
            _nav.NavigateTo(_testVmFactory(topic.Id));
        });
    }

    private async Task LoadAsync()
    {
        await RunSafeAsync(async () =>
        {
            var allTopics = await _topics.GetAllWithQuestionsAsync();

            Groups.Clear();
            var grouped = allTopics
                .GroupBy(t => t.Section?.Module?.Title ?? "Без модуля")
                .OrderBy(g => allTopics.First(t =>
                    (t.Section?.Module?.Title ?? "Без модуля") == g.Key)
                    .Section?.Module?.OrderIndex ?? 0);

            foreach (var g in grouped)
                Groups.Add(new ModuleTestGroup(g.Key, g.ToList()));

            OnPropertyChanged(nameof(IsEmpty));
        });
    }
}

/// <summary>Группа тем с тестами для одного модуля.</summary>
public record ModuleTestGroup(string ModuleTitle, IReadOnlyList<Topic> Topics);
