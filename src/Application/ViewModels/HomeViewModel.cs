// ─── HomeViewModel.cs (обновлённая версия v4.1) ───────────────────────────────
// Файл: src/Application/ViewModels/HomeViewModel.cs
//
// ИЗМЕНЕНИЯ относительно оригинала:
//   • Добавлен SetConspectusRepository() для опционального подключения конспектов
//   • Добавлены PopularConspecti / RecentConspecti + HasPopularConspecti / HasRecentConspecti
//   • LoadAsync теперь также загружает конспекты, если репозиторий подключён
//
// ВАЖНО: поля _unreadCount, SetProgressService(), RefreshReadingProgress()
//        живут в ViewModelExtensions_Progress.cs — здесь НЕ дублируем.

using EduMethodApp.Core.Interfaces;
using EduMethodApp.Core.Models;
using System.Collections.ObjectModel;

namespace EduMethodApp.Application.ViewModels;

public partial class HomeViewModel : BaseViewModel
{
    private readonly IModuleRepository   _modules;
    private readonly ITestService        _testSvc;
    private readonly ICurrentUserService _currentUser;

    // Опциональный репозиторий конспектов — подключается из MainWindow после DI
    private IConspectusRepository? _conspectusRepo;

    // ── Статистика ────────────────────────────────────────────────────────────

    private int    _moduleCount;
    private int    _totalTopics;
    private int    _testsCompleted;
    private double _averageScore;

    public int    ModuleCount    { get => _moduleCount;    set => SetProperty(ref _moduleCount,    value); }
    public int    TotalTopics    { get => _totalTopics;    set => SetProperty(ref _totalTopics,    value); }
    public int    TestsCompleted { get => _testsCompleted; set => SetProperty(ref _testsCompleted, value); }
    public double AverageScore   { get => _averageScore;   set => SetProperty(ref _averageScore,   value); }

    // ── Коллекции ─────────────────────────────────────────────────────────────

    /// <summary>Последние 3 модуля для блока "Продолжить обучение".</summary>
    public ObservableCollection<Module> RecentModules { get; } = new();

    /// <summary>Топ-3 популярных конспекта по количеству скачиваний.</summary>
    public ObservableCollection<ConspectusCardViewModel> PopularConspecti { get; } = new();

    /// <summary>Последние 4 добавленных конспекта.</summary>
    public ObservableCollection<ConspectusCardViewModel> RecentConspecti { get; } = new();

    // ── Вычисляемые свойства для Visibility ──────────────────────────────────

    public bool HasPopularConspecti => PopularConspecti.Count > 0;
    public bool HasRecentConspecti  => RecentConspecti.Count  > 0;

    // ── Команды ───────────────────────────────────────────────────────────────

    public IAsyncCommand LoadCommand { get; }

    // ── Конструктор ───────────────────────────────────────────────────────────

    public HomeViewModel(IModuleRepository modules, ITestService testSvc, ICurrentUserService currentUser)
    {
        _modules     = modules;
        _testSvc     = testSvc;
        _currentUser = currentUser;
        LoadCommand  = new AsyncRelayCommand(LoadAsync);
    }

    // ── Инициализация из MainWindow ───────────────────────────────────────────

    /// <summary>
    /// Подключает IConspectusRepository для отображения конспектов на главной.
    /// Вызывается из MainWindow.xaml.cs после построения DI-контейнера.
    /// </summary>
    public void SetConspectusRepository(IConspectusRepository repo)
    {
        _conspectusRepo = repo;
    }

    // ── Загрузка данных ───────────────────────────────────────────────────────

    private async Task LoadAsync()
    {
        await RunSafeAsync(async () =>
        {
            // ─── 1. Модули ──────────────────────────────────────────────────────
            var allModules = await _modules.GetModulesWithSectionsAsync();
            ModuleCount = allModules.Count;
            TotalTopics = allModules.Sum(m => m.Sections.Sum(s => s.Topics.Count));

            RecentModules.Clear();
            foreach (var m in allModules.Take(3))
                RecentModules.Add(m);

            // ─── 2. Прогресс чтения (определён в ViewModelExtensions_Progress.cs) ─
            if (_progress is not null)
                RefreshReadingProgress(allModules);

            // ─── 3. История тестов ──────────────────────────────────────────────
            var history = await _testSvc.GetHistoryAsync(_currentUser.CurrentUserId);
            TestsCompleted = history.Count;
            AverageScore   = history.Count > 0
                ? history.Average(r => r.Percentage)
                : 0;

            // ─── 4. Конспекты (если репозиторий подключён) ──────────────────────
            if (_conspectusRepo is not null)
                await LoadConspectiAsync();
        });
    }

    private async Task LoadConspectiAsync()
    {
        if (_conspectusRepo is null) return;

        // Популярные (отсортированы по DownloadCount DESC)
        var popular = await _conspectusRepo.GetTopPopularAsync(count: 3);
        PopularConspecti.Clear();
        foreach (var c in popular)
            PopularConspecti.Add(MakeCard(c));

        // Новейшие (отсортированы по CreatedAt DESC)
        var newest = await _conspectusRepo.GetNewestAsync(count: 4);
        RecentConspecti.Clear();
        foreach (var c in newest)
            RecentConspecti.Add(MakeCard(c));

        OnPropertyChanged(nameof(HasPopularConspecti));
        OnPropertyChanged(nameof(HasRecentConspecti));
    }

    // ── Фабрика карточек ──────────────────────────────────────────────────────

    private ConspectusCardViewModel MakeCard(Conspectus c) =>
        new(c,
            onDownload: vm => _ = DownloadAsync(vm),
            onOpen:     vm => OpenFile(vm));

    // ── Действия: скачать / открыть ───────────────────────────────────────────

    private async Task DownloadAsync(ConspectusCardViewModel vm)
    {
        var filePath = vm.FilePath;
        if (string.IsNullOrWhiteSpace(filePath) || !System.IO.File.Exists(filePath))
        {
            System.Diagnostics.Debug.WriteLine($"[HomeVM.Download] Файл не найден: {filePath}");
            return;
        }

        try
        {
            var dlg = new Microsoft.Win32.SaveFileDialog
            {
                FileName   = System.IO.Path.GetFileName(filePath),
                Filter     = "Word документ (*.docx)|*.docx|Все файлы|*.*",
                DefaultExt = ".docx"
            };

            if (dlg.ShowDialog() == true)
            {
                System.IO.File.Copy(filePath, dlg.FileName, overwrite: true);

                if (_conspectusRepo is not null)
                    await _conspectusRepo.IncrementDownloadAsync(vm.Id);

                vm.DownloadCount++;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[HomeVM.Download] Ошибка: {ex.Message}");
        }
    }

    private static void OpenFile(ConspectusCardViewModel vm)
    {
        var filePath = vm.FilePath;
        if (string.IsNullOrWhiteSpace(filePath) || !System.IO.File.Exists(filePath)) return;

        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName        = filePath,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[HomeVM.OpenFile] Ошибка: {ex.Message}");
        }
    }
}
