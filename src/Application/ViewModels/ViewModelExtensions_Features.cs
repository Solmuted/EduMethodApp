// ─── ViewModelExtensions_Features.cs ─────────────────────────────────────────
// Файл: src/Application/ViewModels/ViewModelExtensions_Features.cs
//
// Добавляет в TopicViewModel:
//   • Pomodoro-таймер (25 мин работы / 5 мин перерыв)
//   • Режим «Только текст» (IsPlainText)
//   • Закладки (IsBookmarked / ToggleBookmarkCommand)
//   • Заметки (NoteText / SaveNoteCommand / DiscardNoteCommand)
//   • Stale-флаг (IsStale) для Spaced Repetition
//
// Опирается на поля из ViewModelExtensions_Progress.cs:
//   _progress, _currentUserForProgress, _topicId, _gamVm

using System.Windows.Threading;
using EduMethodApp.Infrastructure;

namespace EduMethodApp.Application.ViewModels;

public partial class TopicViewModel
{
    // ──────────────────────────────────────────────────────────────────────────
    //  UserFeaturesService — внедряется через SetFeaturesService()
    // ──────────────────────────────────────────────────────────────────────────

    private IUserFeaturesService? _features;

    /// <summary>
    /// Вызывается из DI-фабрики (ServiceRegistration) после создания ViewModel.
    /// </summary>
    public void SetFeaturesService(IUserFeaturesService features)
    {
        _features = features;

        var userId  = _currentUserForProgress?.CurrentUserId ?? 1;
        var topicId = _topicId;

        _isBookmarked = _features.IsBookmarked(userId, topicId);
        _noteText     = _features.GetNote(userId, topicId) ?? string.Empty;

        OnPropertyChanged(nameof(IsBookmarked));
        OnPropertyChanged(nameof(BookmarkIcon));
        OnPropertyChanged(nameof(NoteText));
        OnPropertyChanged(nameof(HasNote));
    }

    // ──────────────────────────────────────────────────────────────────────────
    //  Stale (Spaced Repetition)
    // ──────────────────────────────────────────────────────────────────────────

    private bool _isStale;

    /// <summary>true если тема не открывалась более 7 дней.</summary>
    public bool IsStale
    {
        get => _isStale;
        private set => SetProperty(ref _isStale, value);
    }

    /// <summary>
    /// Вызывается из OnTopicLoaded() или из TopicView.OnLoaded после загрузки темы.
    /// </summary>
    public void RefreshStaleFlag()
    {
        if (_progress is null) return;
        var uid   = _currentUserForProgress?.CurrentUserId ?? 1;
        var stale = _progress.GetStaleTopics(uid, new[] { _topicId }, daysAgo: 7);
        IsStale   = stale.Count > 0;
    }

    // ──────────────────────────────────────────────────────────────────────────
    //  Закладки
    // ──────────────────────────────────────────────────────────────────────────

    private bool _isBookmarked;

    public bool IsBookmarked
    {
        get => _isBookmarked;
        private set
        {
            if (SetProperty(ref _isBookmarked, value))
                OnPropertyChanged(nameof(BookmarkIcon));
        }
    }

    /// <summary>Иконка кнопки закладки: ★ / ☆</summary>
    public string BookmarkIcon => _isBookmarked ? "★" : "☆";

    private RelayCommand? _toggleBookmarkCmd;
    public RelayCommand ToggleBookmarkCommand =>
        _toggleBookmarkCmd ??= new RelayCommand(() =>
        {
            if (_features is null) return;
            var uid    = _currentUserForProgress?.CurrentUserId ?? 1;
            var newVal = !_isBookmarked;
            _features.SetBookmark(uid, _topicId, newVal);
            IsBookmarked = newVal;
        });

    // ──────────────────────────────────────────────────────────────────────────
    //  Заметки
    // ──────────────────────────────────────────────────────────────────────────

    private string _noteText = string.Empty;
    private bool   _showNote;

    public string NoteText
    {
        get => _noteText;
        set
        {
            if (SetProperty(ref _noteText, value))
                OnPropertyChanged(nameof(HasNote));
        }
    }

    /// <summary>Есть ли сохранённая заметка к теме.</summary>
    public bool HasNote => !string.IsNullOrWhiteSpace(_noteText);

    public bool ShowNote
    {
        get => _showNote;
        set => SetProperty(ref _showNote, value);
    }

    private RelayCommand? _toggleNoteCmd;
    public RelayCommand ToggleNoteCommand =>
        _toggleNoteCmd ??= new RelayCommand(() => ShowNote = !ShowNote);

    private RelayCommand? _saveNoteCmd;
    public RelayCommand SaveNoteCommand =>
        _saveNoteCmd ??= new RelayCommand(() =>
        {
            if (_features is null) return;
            var uid = _currentUserForProgress?.CurrentUserId ?? 1;
            _features.SaveNote(uid, _topicId, _noteText);
            ShowNote = false;
        });

    private RelayCommand? _discardNoteCmd;
    public RelayCommand DiscardNoteCommand =>
        _discardNoteCmd ??= new RelayCommand(() =>
        {
            if (_features is not null)
            {
                var uid   = _currentUserForProgress?.CurrentUserId ?? 1;
                _noteText = _features.GetNote(uid, _topicId) ?? string.Empty;
                OnPropertyChanged(nameof(NoteText));
                OnPropertyChanged(nameof(HasNote));
            }
            ShowNote = false;
        });

    // ──────────────────────────────────────────────────────────────────────────
    //  Режим «Только текст»
    // ──────────────────────────────────────────────────────────────────────────

    private bool _isPlainText;

    /// <summary>
    /// Когда true — TopicView отображает Topic.Content без Markdown-рендеринга.
    /// </summary>
    public bool IsPlainText
    {
        get => _isPlainText;
        private set => SetProperty(ref _isPlainText, value);
    }

    private RelayCommand? _togglePlainTextCmd;
    public RelayCommand TogglePlainTextCommand =>
        _togglePlainTextCmd ??= new RelayCommand(() => IsPlainText = !IsPlainText);

    // ──────────────────────────────────────────────────────────────────────────
    //  Pomodoro-таймер
    // ──────────────────────────────────────────────────────────────────────────

    private const int WorkSeconds  = 25 * 60;
    private const int BreakSeconds =  5 * 60;

    private DispatcherTimer? _pomTimer;
    private int  _pomSecondsLeft = WorkSeconds;
    private bool _pomIsWork      = true;
    private bool _pomRunning;
    private int  _pomCycles;

    public string PomTimeText    => $"{_pomSecondsLeft / 60:D2}:{_pomSecondsLeft % 60:D2}";
    public string PomPhaseLabel  => _pomIsWork ? "🍅 Работа" : "☕ Перерыв";
    public string PomToggleLabel => _pomRunning ? "⏸ Пауза" : "▶ Старт";
    public int    PomCycles      => _pomCycles;

    /// <summary>Прогресс 0..1 для ProgressBar.</summary>
    public double PomProgress
    {
        get
        {
            int total = _pomIsWork ? WorkSeconds : BreakSeconds;
            return 1.0 - (double)_pomSecondsLeft / total;
        }
    }

    private RelayCommand? _pomToggleCmd;
    public RelayCommand PomToggleCommand =>
        _pomToggleCmd ??= new RelayCommand(PomToggle);

    private RelayCommand? _pomResetCmd;
    public RelayCommand PomResetCommand =>
        _pomResetCmd ??= new RelayCommand(PomReset);

    private void PomToggle()
    {
        if (_pomRunning)
        {
            _pomTimer?.Stop();
            _pomRunning = false;
        }
        else
        {
            if (_pomTimer is null)
            {
                _pomTimer       = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
                _pomTimer.Tick += PomOnTick;
            }
            _pomTimer.Start();
            _pomRunning = true;
        }
        OnPropertyChanged(nameof(PomToggleLabel));
    }

    private void PomOnTick(object? sender, EventArgs e)
    {
        if (_pomSecondsLeft > 0)
        {
            _pomSecondsLeft--;
            OnPropertyChanged(nameof(PomTimeText));
            OnPropertyChanged(nameof(PomProgress));
            return;
        }

        // ── Конец фазы ────────────────────────────────────────────────────────
        _pomTimer!.Stop();
        _pomRunning = false;

        if (_pomIsWork)
        {
            _pomCycles++;
            OnPropertyChanged(nameof(PomCycles));

            var uid = _currentUserForProgress?.CurrentUserId ?? 1;
            _progress?.MarkRead(uid, _topicId);
            if (_gamVm is not null)
                _ = _gamVm.TrackEventAsync("pomodoro_done",
                    $"Цикл #{_pomCycles} — {Topic?.Title}");

            _pomIsWork      = false;
            _pomSecondsLeft = BreakSeconds;
        }
        else
        {
            _pomIsWork      = true;
            _pomSecondsLeft = WorkSeconds;
        }

        RaisePomAllProps();

        // Автозапуск следующей фазы
        _pomTimer.Start();
        _pomRunning = true;
        OnPropertyChanged(nameof(PomToggleLabel));
    }

    private void PomReset()
    {
        _pomTimer?.Stop();
        _pomRunning     = false;
        _pomIsWork      = true;
        _pomSecondsLeft = WorkSeconds;
        _pomCycles      = 0;
        RaisePomAllProps();
    }

    private void RaisePomAllProps()
    {
        OnPropertyChanged(nameof(PomTimeText));
        OnPropertyChanged(nameof(PomProgress));
        OnPropertyChanged(nameof(PomPhaseLabel));
        OnPropertyChanged(nameof(PomToggleLabel));
        OnPropertyChanged(nameof(PomCycles));
    }

    /// <summary>
    /// Вызывается из TopicView при Unloaded — останавливаем таймер при уходе со страницы.
    /// </summary>
    public void StopPomodoro()
    {
        _pomTimer?.Stop();
        _pomRunning = false;
    }

    // ──────────────────────────────────────────────────────────────────────────
    //  Таймер реального чтения
    // ──────────────────────────────────────────────────────────────────────────

    private DispatcherTimer? _readTimer;
    private int _readSeconds;

    /// <summary>Сколько секунд пользователь провёл на теме в этой сессии.</summary>
    public int ReadSeconds => _readSeconds;

    /// <summary>Форматированное время чтения: "3 мин 42 сек" или "42 сек".</summary>
    public string ReadTimeText
    {
        get
        {
            if (_readSeconds < 60) return $"{_readSeconds} сек";
            var m = _readSeconds / 60;
            var s = _readSeconds % 60;
            return s == 0 ? $"{m} мин" : $"{m} мин {s} сек";
        }
    }

    public void StartReadTimer()
    {
        if (_readTimer is not null) return;
        _readTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _readTimer.Tick += (_, _) =>
        {
            _readSeconds++;
            OnPropertyChanged(nameof(ReadSeconds));
            OnPropertyChanged(nameof(ReadTimeText));
        };
        _readTimer.Start();
    }

    public void StopReadTimer()
    {
        _readTimer?.Stop();
        _readTimer = null;
    }

    // ──────────────────────────────────────────────────────────────────────────
    //  Навигация по соседним темам (Ctrl+→ / Ctrl+←)
    // ──────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Инжектируется из ServiceRegistration после создания VM,
    /// чтобы можно было строить соседние TopicViewModel.
    /// </summary>
    public Func<int, TopicViewModel>? TopicVmFactory { get; set; }

    private RelayCommand? _navigateNextTopicCmd;
    public RelayCommand NavigateNextTopicCommand =>
        _navigateNextTopicCmd ??= new RelayCommand(() =>
        {
            var siblings = GetSiblingTopics();
            if (siblings is null) return;
            var idx = siblings.FindIndex(t => t.Id == _topicId);
            if (idx >= 0 && idx < siblings.Count - 1)
                NavigateToTopic(siblings[idx + 1].Id);
        });

    private RelayCommand? _navigatePrevTopicCmd;
    public RelayCommand NavigatePrevTopicCommand =>
        _navigatePrevTopicCmd ??= new RelayCommand(() =>
        {
            var siblings = GetSiblingTopics();
            if (siblings is null) return;
            var idx = siblings.FindIndex(t => t.Id == _topicId);
            if (idx > 0)
                NavigateToTopic(siblings[idx - 1].Id);
        });

    private List<EduMethodApp.Core.Models.Topic>? GetSiblingTopics()
        => Topic?.Section?.Topics?.OrderBy(t => t.Id).ToList();

    private void NavigateToTopic(int topicId)
    {
        if (TopicVmFactory is null) return;
        var vm = TopicVmFactory(topicId);
        _nav.NavigateTo(vm);
        vm.LoadCommand.Execute(null);
    }
}
