// ─── MainWindow.xaml.cs ── v6.0 ───────────────────────────────────────────────
// Новое:
//   • Toast-уведомления вместо MessageBox
//   • Кнопка свернуть окно (MinimizeButton_Click)
//   • Popup горячих клавиш (HotkeysButton_Click)
//   • Breadcrumbs обновляются при навигации

using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using EduMethodApp.Application.ViewModels;
using EduMethodApp.Core.Interfaces;
using EduMethodApp.Infrastructure;
using EduMethodApp.Infrastructure.Data;
using EduMethodApp.Presentation.Views;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EduMethodApp.Presentation;

public partial class MainWindow : Window
{
    private readonly IServiceProvider _services;
    private Storyboard? _fadeIn;

    public MainWindow(IServiceProvider services)
    {
        _services = services;
        InitializeComponent();
        PreviewKeyDown += OnWindowKeyDown;
        Loaded         += OnWindowLoaded;
    }

    private void OnWindowLoaded(object sender, RoutedEventArgs e)
    {
        _fadeIn = (Storyboard)FindResource("PageFadeSlideIn");
        if (ContentArea.RenderTransform is not TranslateTransform)
            ContentArea.RenderTransform = new TranslateTransform();
    }

    private void PlayPageTransition()
    {
        if (_fadeIn is null || ContentArea is null) return;
        ContentArea.Opacity         = 0;
        ContentArea.RenderTransform = new TranslateTransform(0, 20);
        var sb = _fadeIn.Clone();
        sb.Begin(ContentArea, HandoffBehavior.SnapshotAndReplace);
    }

    private void OnWindowKeyDown(object sender, KeyEventArgs e)
    {
        if (DataContext is not MainViewModel vm) return;

        if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
        {
            searchBox.Focus();
            searchBox.SelectAll();
            e.Handled = true;
            return;
        }
        if (e.Key == Key.K && Keyboard.Modifiers == ModifierKeys.Control)
        {
            OpenGlobalSearch(vm);
            e.Handled = true;
            return;
        }
        if (e.Key == Key.Right && Keyboard.Modifiers == ModifierKeys.Control)
        {
            if (_services.GetRequiredService<INavigationService>().Current is TopicViewModel tvm)
                tvm.NavigateNextTopicCommand.Execute(null);
            e.Handled = true;
            return;
        }
        if (e.Key == Key.Left && Keyboard.Modifiers == ModifierKeys.Control)
        {
            if (_services.GetRequiredService<INavigationService>().Current is TopicViewModel tvm)
                tvm.NavigatePrevTopicCommand.Execute(null);
            e.Handled = true;
            return;
        }
        if (e.Key == Key.F11)
        {
            vm.IsFocusMode = !vm.IsFocusMode;
            e.Handled = true;
            return;
        }
        if (e.Key == Key.Escape
            && FocusManager.GetFocusedElement(this) is not System.Windows.Controls.TextBox)
        {
            if (vm.GoBackCommand.CanExecute(null))
                vm.GoBackCommand.Execute(null);
            e.Handled = true;
            return;
        }
        if (Keyboard.Modifiers == ModifierKeys.Alt)
        {
            switch (e.SystemKey)
            {
                case Key.D1: case Key.NumPad1: vm.NavigateHomeCommand.Execute(null);       e.Handled = true; break;
                case Key.D2: case Key.NumPad2: vm.NavigateModulesCommand.Execute(null);    e.Handled = true; break;
                case Key.D3: case Key.NumPad3: vm.NavigateAiCommand.Execute(null);         e.Handled = true; break;
                case Key.D4: case Key.NumPad4: vm.NavigateHistoryCommand.Execute(null);    e.Handled = true; break;
                case Key.D5: case Key.NumPad5: vm.NavigateConspectusCommand.Execute(null); e.Handled = true; break;
                case Key.D6: case Key.NumPad6: vm.NavigateTestsCommand.Execute(null);      e.Handled = true; break;
                case Key.D7: case Key.NumPad7: vm.NavigateProgressCommand.Execute(null);   e.Handled = true; break;
                case Key.D8: case Key.NumPad8: vm.NavigateBookmarksCommand.Execute(null);  e.Handled = true; break;
            }
        }
    }

    protected override void OnContentRendered(EventArgs e)
    {
        base.OnContentRendered(e);
        if (DataContext is not MainViewModel vm) return;

        var nav          = _services.GetRequiredService<INavigationService>();
        var progress     = _services.GetRequiredService<IReadingProgressService>();
        var conspRepo    = _services.GetRequiredService<IConspectusRepository>();
        var gamification = _services.GetRequiredService<GamificationViewModel>();

        nav.Navigated += (_, _) => Dispatcher.Invoke(PlayPageTransition);

        // ── Глобальный обработчик ошибок из RunSafeAsync ─────────────────────
        BaseViewModel.ErrorOccurred += (_, args) =>
            Dispatcher.Invoke(() => ShowErrorToast(args.Message));

        vm.Gamification = gamification;
        _ = gamification.RefreshAsync();
        gamification.GamificationEventFired += (emoji, title, desc) =>
            Dispatcher.Invoke(() => ShowToast(emoji, title, desc));

        // ── Профиль пользователя ─────────────────────────────────────────────
        var currentUser = _services.GetRequiredService<ICurrentUserService>();
        UpdateProfileUI(currentUser.CurrentUserName);
        currentUser.UserChanged += async (_, args) =>
        {
            await Dispatcher.InvokeAsync(async () =>
            {
                UpdateProfileUI(args.Name);

                // Перезагрузить главную страницу под новым пользователем
                var homeVm = _services.GetRequiredService<HomeViewModel>();
                homeVm.SetProgressService(progress);
                homeVm.SetConspectusRepository(conspRepo);
                await homeVm.LoadCommand.ExecuteAsync(null);

                await gamification.RefreshAsync();
                ShowToast("👋", "Профиль переключён", $"Привет, {args.Name}!");
            });
        };

        vm.SetNavigationHandlers(
            home: async () =>
            {
                vm.ActiveTab = "Home";
                var homeVm = _services.GetRequiredService<HomeViewModel>();
                homeVm.SetProgressService(progress);
                homeVm.SetConspectusRepository(conspRepo);
                nav.NavigateTo(homeVm);
                homeVm.LoadCommand.Execute(null);
                homeVm.PropertyChanged += (_, ev) =>
                {
                    if (ev.PropertyName == nameof(HomeViewModel.UnreadCount))
                        vm.UnreadTopicsCount = homeVm.UnreadCount;
                };
                await Task.CompletedTask;
            },
            modules: async () =>
            {
                vm.ActiveTab = "Modules";
                var modulesVm = _services.GetRequiredService<ModulesViewModel>();
                nav.NavigateTo(modulesVm);
                modulesVm.LoadCommand.Execute(null);
                vm.UnreadTopicsCount = 0;
                await Task.CompletedTask;
            },
            ai: async () =>
            {
                vm.ActiveTab = "Ai";
                nav.NavigateTo(_services.GetRequiredService<AiTutorViewModel>());
                await Task.CompletedTask;
            },
            history: async () =>
            {
                vm.ActiveTab = "History";
                var histVm = _services.GetRequiredService<HistoryViewModel>();
                histVm.NavigateToTestHandler = async topicId =>
                {
                    vm.ActiveTab = "Tests";
                    var testVm = _services.GetRequiredService<Func<int, TestViewModel>>()
                                         .Invoke(topicId);
                    nav.NavigateTo(testVm);
                    await Task.CompletedTask;
                };
                nav.NavigateTo(histVm);
                histVm.LoadCommand.Execute(null);
                await Task.CompletedTask;
            },
            conspectus: async () =>
            {
                vm.ActiveTab = "Conspectus";
                var cVm = _services.GetRequiredService<ConspectusViewModel>();
                nav.NavigateTo(cVm);
                cVm.LoadCommand.Execute(null);
                await Task.CompletedTask;
            },
            tests: async () =>
            {
                vm.ActiveTab = "Tests";
                var testsVm = _services.GetRequiredService<TestsViewModel>();
                nav.NavigateTo(testsVm);
                testsVm.LoadCommand.Execute(null);
                await Task.CompletedTask;
            },
            progress: async () =>
            {
                vm.ActiveTab = "Progress";
                var progressVm = _services.GetRequiredService<ProgressViewModel>();
                nav.NavigateTo(progressVm);
                progressVm.LoadCommand.Execute(null);
                await Task.CompletedTask;
            },
            bookmarks: async () =>
            {
                vm.ActiveTab = "Bookmarks";
                var bookmarksVm = _services.GetRequiredService<BookmarksContainerViewModel>();
                nav.NavigateTo(bookmarksVm);
                await Task.CompletedTask;
            }
        );

        vm.NavigateSearchResultHandler = async result =>
        {
            vm.ActiveTab = "Modules";
            var topicVm = _services.GetRequiredService<Func<int, TopicViewModel>>()
                                   .Invoke(result.TopicId);
            topicVm.SetProgressService(progress);
            nav.NavigateTo(topicVm);
            topicVm.LoadCommand.Execute(null);
            await Task.CompletedTask;
        };

        vm.NavigateHomeCommand.Execute(null);
    }

    private void OpenGlobalSearch(MainViewModel vm)
    {
        var nav      = _services.GetRequiredService<INavigationService>();
        var progress = _services.GetRequiredService<IReadingProgressService>();
        var searchWin = new GlobalSearchWindow(_services);

        searchWin.NavigateToTopicId = topicId =>
        {
            vm.ActiveTab = "Modules";
            var topicVm = _services.GetRequiredService<Func<int, TopicViewModel>>()
                                   .Invoke(topicId);
            topicVm.SetProgressService(progress);
            nav.NavigateTo(topicVm);
            topicVm.LoadCommand.Execute(null);
        };
        searchWin.NavigateToConspectusId = _ => vm.NavigateConspectusCommand.Execute(null);
        searchWin.NavigateToQuestionTopicId = topicId =>
        {
            vm.ActiveTab = "Modules";
            var topicVm = _services.GetRequiredService<Func<int, TopicViewModel>>()
                                   .Invoke(topicId);
            topicVm.SetProgressService(progress);
            nav.NavigateTo(topicVm);
            topicVm.LoadCommand.Execute(null);
        };

        searchWin.Owner = this;
        searchWin.Show();
    }

    // ── Профиль ──────────────────────────────────────────────────────────────

    private void ProfileSwitchButton_Click(object sender, RoutedEventArgs e)
    {
        var dbFactory   = _services.GetRequiredService<IDbContextFactory<AppDbContext>>();
        var currentUser = _services.GetRequiredService<ICurrentUserService>();
        var navigation  = _services.GetRequiredService<INavigationService>();
        var win = new ProfileSwitcherWindow(dbFactory, currentUser, navigation) { Owner = this };
        win.ShowDialog();
    }

    private void UpdateProfileUI(string name)
    {
        ProfileNameText.Text   = name;
        ProfileAvatarText.Text = name.Length > 0 ? name[0].ToString().ToUpper() : "?";
    }

    // ── Кнопки топбара ───────────────────────────────────────────────────────



    private void ExitButton_Click(object sender, RoutedEventArgs e)
        => System.Windows.Application.Current.Shutdown();

    private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        => WindowState = WindowState.Minimized;

    private void HotkeysButton_Click(object sender, RoutedEventArgs e)
        => HotkeysPopup.IsOpen = !HotkeysPopup.IsOpen;

    // ── Toast-уведомления ────────────────────────────────────────────────────

    private void ShowToast(string emoji, string title, string description)
    {
        // Build toast card
        var card = new Border
        {
            CornerRadius    = new CornerRadius(14),
            Padding         = new Thickness(16, 12, 16, 12),
            Margin          = new Thickness(0, 8, 0, 0),
            MinWidth        = 300,
            MaxWidth        = 380,
            Opacity         = 0,
            RenderTransform = new TranslateTransform(40, 0),
        };

        // Theme-aware background
        var isDark = (DataContext as MainViewModel)?.IsDarkTheme ?? true;
        card.Background   = new SolidColorBrush(isDark
            ? (Color)ColorConverter.ConvertFromString("#1E2240")
            : (Color)ColorConverter.ConvertFromString("#FFFFFF"));
        card.BorderThickness = new Thickness(1);
        card.BorderBrush  = new SolidColorBrush(isDark
            ? (Color)ColorConverter.ConvertFromString("#2C3460")
            : (Color)ColorConverter.ConvertFromString("#E5E9F2"));
        card.Effect = new System.Windows.Media.Effects.DropShadowEffect
        {
            BlurRadius = 20, ShadowDepth = 4, Opacity = 0.2,
            Color = Colors.Black
        };

        var accentBar = new Border
        {
            Width = 4, CornerRadius = new CornerRadius(2),
            Margin = new Thickness(0, 0, 12, 0),
        };
        accentBar.Background = new LinearGradientBrush(
            (Color)ColorConverter.ConvertFromString("#818CF8"),
            (Color)ColorConverter.ConvertFromString("#F59E0B"),
            90);

        var emojiBlock = new TextBlock
        {
            Text = emoji, FontSize = 22,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 10, 0)
        };

        var titleBlock = new TextBlock
        {
            Text = title, FontSize = 13, FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(isDark ? Colors.White
                : (Color)ColorConverter.ConvertFromString("#111827")),
            TextWrapping = TextWrapping.Wrap
        };
        var descBlock = new TextBlock
        {
            Text = description, FontSize = 11,
            Foreground = new SolidColorBrush(isDark
                ? (Color)ColorConverter.ConvertFromString("#8892B0")
                : (Color)ColorConverter.ConvertFromString("#6B7280")),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 3, 0, 0)
        };

        var textStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        textStack.Children.Add(titleBlock);
        textStack.Children.Add(descBlock);

        var inner = new Grid();
        inner.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        inner.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        inner.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        Grid.SetColumn(accentBar, 0);
        Grid.SetColumn(emojiBlock, 1);
        Grid.SetColumn(textStack, 2);
        inner.Children.Add(accentBar);
        inner.Children.Add(emojiBlock);
        inner.Children.Add(textStack);

        card.Child = inner;
        ToastHost.Children.Add(card);

        // Animate IN: slide + fade
        var slideIn = new DoubleAnimation(40, 0, TimeSpan.FromMilliseconds(320))
            { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
        var fadeIn  = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(280));

        ((TranslateTransform)card.RenderTransform).BeginAnimation(
            TranslateTransform.XProperty, slideIn);
        card.BeginAnimation(OpacityProperty, fadeIn);

        // Auto-dismiss after 4 s
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            DismissToast(card);
        };
        timer.Start();

        // Click to dismiss early
        card.MouseLeftButtonDown += (_, _) => { timer.Stop(); DismissToast(card); };
    }

    private void DismissToast(Border card)
    {
        var fadeOut = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(250));
        var slideOut = new DoubleAnimation(0, 40, TimeSpan.FromMilliseconds(250))
            { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn } };

        fadeOut.Completed += (_, _) => ToastHost.Children.Remove(card);

        card.BeginAnimation(OpacityProperty, fadeOut);
        ((TranslateTransform)card.RenderTransform).BeginAnimation(
            TranslateTransform.XProperty, slideOut);
    }

    /// <summary>Показывает красный toast для ошибок из RunSafeAsync и необработанных исключений.</summary>
    public void ShowErrorToast(string message)
    {
        // Обрезаем слишком длинные сообщения — не нужно показывать stack trace
        var displayMessage = message.Length > 200 ? message[..200] + "…" : message;
        ShowToast("⚠️", "Произошла ошибка", displayMessage);

        // Дополнительно перекрашиваем последний добавленный toast в красный акцент
        if (ToastHost.Children.Count > 0 &&
            ToastHost.Children[^1] is Border lastCard)
        {
            var isDark = (DataContext as MainViewModel)?.IsDarkTheme ?? true;
            lastCard.BorderBrush = new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString("#EF4444"));

            // Перекрасить акцентную полосу
            if (lastCard.Child is Grid grid &&
                grid.Children.Count > 0 &&
                grid.Children[0] is Border accentBar)
            {
                accentBar.Background = new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#EF4444"));
            }
        }
    }
}
