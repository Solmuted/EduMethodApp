// ─── GlobalSearchWindow.xaml.cs ───────────────────────────────────────────────
// Файл: src/Presentation/Views/GlobalSearchWindow.xaml.cs

using System.Windows;
using System.Windows.Input;
using EduMethodApp.Application.ViewModels;
using EduMethodApp.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace EduMethodApp.Presentation.Views;

public partial class GlobalSearchWindow : Window
{
    private readonly GlobalSearchViewModel _vm;
    private readonly IServiceProvider      _services;

    // Callbacks, подключаемые из MainWindow
    public Action<int>? NavigateToTopicId      { get; set; }
    public Action<int>? NavigateToConspectusId { get; set; }
    public Action<int>? NavigateToQuestionTopicId { get; set; }

    public GlobalSearchWindow(IServiceProvider services)
    {
        _services = services;

        _vm = new GlobalSearchViewModel(
            services.GetRequiredService<ISearchService>(),
            services.GetRequiredService<IConspectusRepository>(),
            services.GetRequiredService<ITopicRepository>());

        _vm.NavigateToTopic = hit =>
        {
            NavigateToTopicId?.Invoke(hit.TopicId);
            Close();
        };

        _vm.NavigateToConspectus = hit =>
        {
            NavigateToConspectusId?.Invoke(hit.ConspectusId);
            Close();
        };

        _vm.NavigateToQuestion = hit =>
        {
            // Открываем тему, в которой находится вопрос
            NavigateToQuestionTopicId?.Invoke(hit.TopicId);
            Close();
        };

        DataContext = _vm;
        InitializeComponent();

        Loaded += (_, _) =>
        {
            SearchInput.Focus();
            SearchInput.SelectAll();
        };

        // Синхронизируем активную вкладку с подсветкой кнопок
        _vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(GlobalSearchViewModel.ActiveTab))
                UpdateTabStyles();
        };
    }

    // ── Keyboard ──────────────────────────────────────────────────────────────

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Escape:
                Close();
                e.Handled = true;
                break;

            case Key.Enter:
                OpenFirstResult();
                e.Handled = true;
                break;

            case Key.Tab:
                _vm.ActiveTab = (_vm.ActiveTab + 1) % 3;
                e.Handled = true;
                break;
        }
    }

    private void OpenFirstResult()
    {
        switch (_vm.ActiveTab)
        {
            case 0 when _vm.TopicHits.Count > 0:
                _vm.OpenTopicCommand.Execute(_vm.TopicHits[0]);
                break;
            case 1 when _vm.ConspectusHits.Count > 0:
                _vm.OpenConspectusCommand.Execute(_vm.ConspectusHits[0]);
                break;
            case 2 when _vm.QuestionHits.Count > 0:
                _vm.OpenQuestionCommand.Execute(_vm.QuestionHits[0]);
                break;
        }
    }

    // ── Tab buttons ───────────────────────────────────────────────────────────

    private void TabTopics_Click(object sender, RoutedEventArgs e)    => _vm.ActiveTab = 0;
    private void TabConspectus_Click(object sender, RoutedEventArgs e) => _vm.ActiveTab = 1;
    private void TabQuestions_Click(object sender, RoutedEventArgs e)  => _vm.ActiveTab = 2;

    private void UpdateTabStyles()
    {
        var active   = "#4F63D2";
        var inactive = "#5A6380";

        TabTopics.Foreground     = new System.Windows.Media.SolidColorBrush(
            _vm.ActiveTab == 0 ? (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(active)
                               : (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(inactive));

        TabConspectus.Foreground = new System.Windows.Media.SolidColorBrush(
            _vm.ActiveTab == 1 ? (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(active)
                               : (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(inactive));

        TabQuestions.Foreground  = new System.Windows.Media.SolidColorBrush(
            _vm.ActiveTab == 2 ? (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(active)
                               : (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(inactive));
    }

    // ── Backdrop click closes window ──────────────────────────────────────────
    private void OnBackdropClick(object sender, MouseButtonEventArgs e) => Close();
}
