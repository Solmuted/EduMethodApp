// OnboardingWindow.xaml.cs
// Полностью построен в коде — без .xaml-файла, чтобы избежать проблем с компиляцией ресурсов.
// Вся логика (навигация, валидация, результаты) находится в OnboardingViewModel.
// Window отвечает только за построение дерева контролов и биндинг.

using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using EduMethodApp.Application.ViewModels;
using EduMethodApp.Core.Models;

namespace EduMethodApp.Presentation.Views;

public class OnboardingWindow : Window
{
    // ── Результаты (проксируются из ViewModel) ────────────────────────────────
    public bool         Completed         => _vm.Completed;
    public string       UserName          => _vm.UserName;
    public List<int>    SelectedModuleIds => _vm.SelectedModuleIds;
    public string?      GroqApiKey        => _vm.GroqApiKey;

    private readonly OnboardingViewModel _vm;

    // PasswordBox не поддерживает двустороннее Binding — храним ссылку
    private readonly PasswordBox _apiKeyBox = new();

    private static SolidColorBrush B(string hex) =>
        new((Color)ColorConverter.ConvertFromString(hex));

    private static readonly SolidColorBrush Purple = B("#5E6AD2");
    private static readonly SolidColorBrush Green  = B("#22C55E");
    private static readonly SolidColorBrush Dim    = B("#2C3060");
    private static readonly SolidColorBrush Muted  = B("#4A5285");

    // ═══════════════════════════════════════════════════════════════════════════
    public OnboardingWindow(IEnumerable<Module> modules)
    {
        _vm = new OnboardingViewModel(modules);
        DataContext = _vm;
        _vm.CloseRequested += () => Close();

        base.Title = "Добро пожаловать";
        Width  = 780;
        Height = 520;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        ResizeMode = ResizeMode.NoResize;
        Background = Brushes.Transparent;
        FontFamily = new FontFamily("Segoe UI");

        Content = BuildRoot();
    }

    // ═══════════════════════════════════════════════════════════════════════════
    //  Layout
    // ═══════════════════════════════════════════════════════════════════════════

    private UIElement BuildRoot()
    {
        var outer = new Border
        {
            CornerRadius = new CornerRadius(16),
            ClipToBounds = true,
            Background   = new LinearGradientBrush(
                Color.FromRgb(8, 11, 24), Color.FromRgb(13, 17, 40),
                new Point(0, 0), new Point(1, 1))
        };

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(220) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var sidebar = BuildSidebar();
        Grid.SetColumn(sidebar, 0);
        grid.Children.Add(sidebar);

        var right = BuildRightPanel();
        Grid.SetColumn(right, 1);
        grid.Children.Add(right);

        outer.Child = grid;
        return outer;
    }

    private UIElement BuildSidebar()
    {
        var border = new Border
        {
            Background      = B("#06090F"),
            BorderBrush     = B("#1A1F38"),
            BorderThickness = new Thickness(0, 0, 1, 0)
        };
        var dock = new DockPanel();

        var logoArea = new StackPanel { Margin = new Thickness(24, 28, 24, 32) };
        var badge = new Border
        {
            Width = 44, Height = 44,
            CornerRadius        = new CornerRadius(11),
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin              = new Thickness(0, 0, 0, 16),
            Background          = new LinearGradientBrush(
                Color.FromRgb(79, 99, 210), Color.FromRgb(124, 58, 237),
                new Point(0, 0), new Point(1, 1)),
            Effect = new DropShadowEffect
                { Color = Color.FromRgb(79, 99, 210), BlurRadius = 14, ShadowDepth = 0, Opacity = 0.6 },
            Child = new TextBlock
            {
                Text = "ЭМП", Foreground = Brushes.White,
                FontWeight = FontWeights.Bold, FontSize = 11,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment   = VerticalAlignment.Center
            }
        };
        logoArea.Children.Add(badge);
        logoArea.Children.Add(new TextBlock
            { Text = "Настройка", Foreground = Brushes.White, FontWeight = FontWeights.SemiBold, FontSize = 18 });
        logoArea.Children.Add(new TextBlock
            { Text = "Быстрый старт", Foreground = Muted, FontSize = 12, Margin = new Thickness(0, 4, 0, 0) });

        DockPanel.SetDock(logoArea, Dock.Top);
        dock.Children.Add(logoArea);

        var hintBorder = new Border { Padding = new Thickness(20, 16, 20, 16) };
        hintBorder.Child = new TextBlock
        {
            Text = "Всё можно изменить позже в настройках приложения.",
            TextWrapping = TextWrapping.Wrap, FontSize = 11, Foreground = B("#2A3050")
        };
        DockPanel.SetDock(hintBorder, Dock.Bottom);
        dock.Children.Add(hintBorder);

        dock.Children.Add(BuildStepIndicatorsList());
        border.Child = dock;
        return border;
    }

    private FrameworkElement BuildStepIndicatorsList()
    {
        // Рисуем индикаторы в ItemsControl с DataTemplate
        var ic = new ItemsControl { Margin = new Thickness(24, 0, 24, 0) };
        ic.SetBinding(ItemsControl.ItemsSourceProperty,
            new Binding(nameof(OnboardingViewModel.StepIndicators)));

        var rowFactory = new FrameworkElementFactory(typeof(StackPanel));
        rowFactory.SetValue(StackPanel.OrientationProperty, Orientation.Horizontal);
        rowFactory.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 0, 0, 18));

        // Кружок
        var dotFactory = new FrameworkElementFactory(typeof(Border));
        dotFactory.SetValue(FrameworkElement.WidthProperty,    28.0);
        dotFactory.SetValue(FrameworkElement.HeightProperty,   28.0);
        dotFactory.SetValue(Border.CornerRadiusProperty,       new CornerRadius(14));
        dotFactory.SetValue(FrameworkElement.MarginProperty,   new Thickness(0, 0, 12, 0));
        dotFactory.SetValue(Border.BorderThicknessProperty,    new Thickness(1.5));

        var dotStyle = new Style(typeof(Border));
        dotStyle.Setters.Add(new Setter(Border.BackgroundProperty, Brushes.Transparent));
        dotStyle.Setters.Add(new Setter(Border.BorderBrushProperty, Dim));

        var activeTrig = new DataTrigger
            { Binding = new Binding(nameof(StepIndicatorVm.IsActive)), Value = true };
        activeTrig.Setters.Add(new Setter(Border.BackgroundProperty, Purple));
        activeTrig.Setters.Add(new Setter(Border.BorderBrushProperty, Purple));
        dotStyle.Triggers.Add(activeTrig);

        var doneTrig = new DataTrigger
            { Binding = new Binding(nameof(StepIndicatorVm.IsCompleted)), Value = true };
        doneTrig.Setters.Add(new Setter(Border.BackgroundProperty, Green));
        doneTrig.Setters.Add(new Setter(Border.BorderBrushProperty, Green));
        dotStyle.Triggers.Add(doneTrig);

        dotFactory.SetValue(FrameworkElement.StyleProperty, dotStyle);

        var innerText = new FrameworkElementFactory(typeof(TextBlock));
        innerText.SetBinding(TextBlock.TextProperty,
            new Binding(nameof(StepIndicatorVm.DotText)));
        innerText.SetValue(TextBlock.FontSizeProperty,            12.0);
        innerText.SetValue(TextBlock.FontWeightProperty,          FontWeights.SemiBold);
        innerText.SetValue(TextBlock.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        innerText.SetValue(TextBlock.VerticalAlignmentProperty,   VerticalAlignment.Center);

        var innerStyle = new Style(typeof(TextBlock));
        innerStyle.Setters.Add(new Setter(TextBlock.ForegroundProperty, Brushes.Gray));
        var activeInnerTrig = new DataTrigger
            { Binding = new Binding(nameof(StepIndicatorVm.IsActive)), Value = true };
        activeInnerTrig.Setters.Add(new Setter(TextBlock.ForegroundProperty, Brushes.White));
        innerStyle.Triggers.Add(activeInnerTrig);
        var doneInnerTrig = new DataTrigger
            { Binding = new Binding(nameof(StepIndicatorVm.IsCompleted)), Value = true };
        doneInnerTrig.Setters.Add(new Setter(TextBlock.ForegroundProperty, Brushes.White));
        innerStyle.Triggers.Add(doneInnerTrig);
        innerText.SetValue(FrameworkElement.StyleProperty, innerStyle);

        dotFactory.AppendChild(innerText);

        // Подпись
        var lblFactory = new FrameworkElementFactory(typeof(TextBlock));
        lblFactory.SetBinding(TextBlock.TextProperty,
            new Binding(nameof(StepIndicatorVm.Label)));
        lblFactory.SetValue(TextBlock.FontSizeProperty,          13.0);
        lblFactory.SetValue(TextBlock.VerticalAlignmentProperty, VerticalAlignment.Center);

        var lblStyle = new Style(typeof(TextBlock));
        lblStyle.Setters.Add(new Setter(TextBlock.ForegroundProperty, Brushes.Gray));
        var activeLblTrig = new DataTrigger
            { Binding = new Binding(nameof(StepIndicatorVm.IsActive)), Value = true };
        activeLblTrig.Setters.Add(new Setter(TextBlock.ForegroundProperty, Brushes.White));
        lblStyle.Triggers.Add(activeLblTrig);
        var doneLblTrig = new DataTrigger
            { Binding = new Binding(nameof(StepIndicatorVm.IsCompleted)), Value = true };
        doneLblTrig.Setters.Add(new Setter(TextBlock.ForegroundProperty, B("#4ADE80")));
        lblStyle.Triggers.Add(doneLblTrig);
        lblFactory.SetValue(FrameworkElement.StyleProperty, lblStyle);

        rowFactory.AppendChild(dotFactory);
        rowFactory.AppendChild(lblFactory);
        ic.ItemTemplate = new DataTemplate { VisualTree = rowFactory };
        return ic;
    }

    private UIElement BuildRightPanel()
    {
        var grid = new Grid();

        var drag = new Border
        {
            Background        = Brushes.Transparent,
            VerticalAlignment = VerticalAlignment.Top,
            Height            = 50,
            Margin            = new Thickness(0, 0, 50, 0)
        };
        drag.MouseLeftButtonDown += (_, _) => { try { DragMove(); } catch { } };
        grid.Children.Add(drag);

        var closeBtn = new Button
        {
            Content             = "✕",
            Width               = 32,
            Height              = 32,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment   = VerticalAlignment.Top,
            Margin              = new Thickness(0, 16, 16, 0),
            Background          = Brushes.Transparent,
            BorderThickness     = new Thickness(0),
            Foreground          = B("#3A4070"),
            FontSize            = 14,
            Cursor              = Cursors.Hand
        };
        closeBtn.SetBinding(ButtonBase.CommandProperty,
            new Binding(nameof(OnboardingViewModel.CloseCommand)));
        grid.Children.Add(closeBtn);

        var container = new Grid
        {
            Margin            = new Thickness(40, 55, 40, 0),
            VerticalAlignment = VerticalAlignment.Top
        };
        container.Children.Add(BuildStep1());
        container.Children.Add(BuildStep2());
        container.Children.Add(BuildStep3());
        grid.Children.Add(container);

        var navRow = new StackPanel
        {
            Orientation         = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment   = VerticalAlignment.Bottom,
            Margin              = new Thickness(0, 0, 40, 36)
        };

        var backBtn = new Button { Content = "← Назад", Margin = new Thickness(0, 0, 12, 0) };
        StyleGhost(backBtn);
        backBtn.SetBinding(ButtonBase.CommandProperty,
            new Binding(nameof(OnboardingViewModel.BackCommand)));
        backBtn.SetBinding(UIElement.VisibilityProperty,
            new Binding(nameof(OnboardingViewModel.CanGoBack))
            { Converter = new BooleanToVisibilityConverter() });

        var nextBtn = new Button();
        StylePrimary(nextBtn);
        nextBtn.SetBinding(ContentControl.ContentProperty,
            new Binding(nameof(OnboardingViewModel.NextButtonLabel)));
        nextBtn.Click += (_, _) =>
        {
            _vm.SetApiKey(_apiKeyBox.Password);
            _vm.TryAdvance();
        };

        navRow.Children.Add(backBtn);
        navRow.Children.Add(nextBtn);
        grid.Children.Add(navRow);

        return grid;
    }

    // ─── Шаг 1: имя ───────────────────────────────────────────────────────────

    private StackPanel BuildStep1()
    {
        var panel = new StackPanel();
        BindBoolToVisible(panel, nameof(OnboardingViewModel.IsStep1));

        panel.Children.Add(Heading("Как вас зовут?"));
        panel.Children.Add(Sub("Ваше имя будет отображаться в приветствии и статистике."));
        panel.Children.Add(FieldLbl("Имя или псевдоним"));

        var nameBox = new TextBox { MaxLength = 60 };
        StyleTb(nameBox);
        nameBox.SetBinding(TextBox.TextProperty,
            new Binding(nameof(OnboardingViewModel.NameInput))
                { UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged });
        nameBox.KeyDown += (_, e) => { if (e.Key == Key.Enter) _vm.TryAdvance(); };
        panel.Children.Add(nameBox);

        Loaded += (_, _) => nameBox.Focus();

        var nameError = new TextBlock { Foreground = B("#EF4444"), FontSize = 12, Margin = new Thickness(0, 8, 0, 0) };
        nameError.SetBinding(TextBlock.TextProperty,
            new Binding(nameof(OnboardingViewModel.NameError)));
        nameError.SetBinding(UIElement.VisibilityProperty,
            new Binding(nameof(OnboardingViewModel.NameError))
                { Converter = new StringNotEmptyToVisibilityConverter() });
        panel.Children.Add(nameError);

        return panel;
    }

    // ─── Шаг 2: модули ────────────────────────────────────────────────────────

    private StackPanel BuildStep2()
    {
        var panel = new StackPanel();
        BindBoolToVisible(panel, nameof(OnboardingViewModel.IsStep2));

        panel.Children.Add(Heading("Выберите модули"));
        panel.Children.Add(Sub("Отметьте темы, которые вам интересны. Остальные можно добавить позже."));

        var ic = new ItemsControl();
        ic.SetBinding(ItemsControl.ItemsSourceProperty,
            new Binding(nameof(OnboardingViewModel.Modules)));

        var itemFactory = new FrameworkElementFactory(typeof(Border));
        itemFactory.SetValue(Border.BackgroundProperty,      B("#0D1020"));
        itemFactory.SetValue(Border.BorderBrushProperty,     B("#2C3460"));
        itemFactory.SetValue(Border.BorderThicknessProperty, new Thickness(1.5));
        itemFactory.SetValue(Border.CornerRadiusProperty,    new CornerRadius(8));
        itemFactory.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 0, 0, 8));
        itemFactory.SetValue(FrameworkElement.CursorProperty,       Cursors.Hand);
        itemFactory.AddHandler(Border.MouseLeftButtonDownEvent,
            new MouseButtonEventHandler((s, _) =>
            {
                if (s is Border b && b.Child is CheckBox cb)
                    cb.IsChecked = !cb.IsChecked;
            }));

        var cbFactory = new FrameworkElementFactory(typeof(CheckBox));
        cbFactory.SetBinding(ToggleButton.IsCheckedProperty,
            new Binding(nameof(ModuleSelectionItem.IsSelected)) { Mode = BindingMode.TwoWay });
        cbFactory.SetBinding(ContentControl.ContentProperty,
            new Binding(nameof(ModuleSelectionItem.Title)));
        cbFactory.SetValue(Control.ForegroundProperty,                   Brushes.White);
        cbFactory.SetValue(Control.FontSizeProperty,                     13.0);
        cbFactory.SetValue(Control.VerticalContentAlignmentProperty,     VerticalAlignment.Center);
        cbFactory.SetValue(FrameworkElement.MarginProperty,              new Thickness(14, 10, 14, 10));

        itemFactory.AppendChild(cbFactory);
        ic.ItemTemplate = new DataTemplate { VisualTree = itemFactory };

        var scroll = new ScrollViewer
        {
            MaxHeight                  = 230,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content                    = ic
        };
        panel.Children.Add(scroll);

        var moduleError = new TextBlock { Foreground = B("#EF4444"), FontSize = 12, Margin = new Thickness(0, 8, 0, 0) };
        moduleError.SetBinding(TextBlock.TextProperty,
            new Binding(nameof(OnboardingViewModel.ModuleError)));
        moduleError.SetBinding(UIElement.VisibilityProperty,
            new Binding(nameof(OnboardingViewModel.ModuleError))
                { Converter = new StringNotEmptyToVisibilityConverter() });
        panel.Children.Add(moduleError);

        return panel;
    }

    // ─── Шаг 3: API ключ ─────────────────────────────────────────────────────

    private StackPanel BuildStep3()
    {
        var panel = new StackPanel();
        BindBoolToVisible(panel, nameof(OnboardingViewModel.IsStep3));

        panel.Children.Add(Heading("ИИ-ассистент"));
        panel.Children.Add(Sub(
            "Введите API-ключ Groq для разблокировки ИИ-функций: генерация конспектов, чат, адаптивные тесты. Ключ хранится локально."));
        panel.Children.Add(FieldLbl("API-ключ Groq (необязательно)"));

        StylePb(_apiKeyBox);
        panel.Children.Add(_apiKeyBox);

        var hintBox = new Border
        {
            Background      = B("#0A0F1E"),
            BorderBrush     = B("#1A2040"),
            BorderThickness = new Thickness(1),
            CornerRadius    = new CornerRadius(8),
            Padding         = new Thickness(14, 12, 14, 12),
            Margin          = new Thickness(0, 14, 0, 0)
        };
        var hintRow = new StackPanel { Orientation = Orientation.Horizontal };
        hintRow.Children.Add(new TextBlock
            { Text = "💡", FontSize = 14, Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Top });
        hintRow.Children.Add(new TextBlock
        {
            TextWrapping = TextWrapping.Wrap, FontSize = 12, Foreground = Muted,
            Text = "Получите бесплатный ключ на console.groq.com. Без ключа ИИ-функции недоступны, остальное работает в полном объёме."
        });
        hintBox.Child = hintRow;
        panel.Children.Add(hintBox);

        return panel;
    }

    // ═══════════════════════════════════════════════════════════════════════════
    //  Style helpers
    // ═══════════════════════════════════════════════════════════════════════════

    private static void BindBoolToVisible(FrameworkElement el, string path)
        => el.SetBinding(UIElement.VisibilityProperty,
            new Binding(path) { Converter = new BooleanToVisibilityConverter() });

    private static TextBlock Heading(string t) => new()
        { Text = t, Foreground = Brushes.White, FontSize = 24, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 6) };

    private static TextBlock Sub(string t) => new()
        { Text = t, Foreground = B("#4A5285"), FontSize = 13, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 24) };

    private static TextBlock FieldLbl(string t) => new()
        { Text = t, Foreground = B("#6B7CC4"), FontSize = 12, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 8) };

    private static void StyleTb(TextBox tb)
    {
        tb.Background = B("#0D1020"); tb.Foreground = Brushes.White;
        tb.BorderBrush = B("#2C3460"); tb.BorderThickness = new Thickness(1.5);
        tb.Padding = new Thickness(14, 10, 14, 10); tb.FontSize = 14;
        tb.CaretBrush = B("#818CF8");
    }

    private static void StylePb(PasswordBox pb)
    {
        pb.Background = B("#0D1020"); pb.Foreground = Brushes.White;
        pb.BorderBrush = B("#2C3460"); pb.BorderThickness = new Thickness(1.5);
        pb.Padding = new Thickness(14, 10, 14, 10); pb.FontSize = 14;
    }

    private static void StylePrimary(Button btn)
    {
        btn.Background = new LinearGradientBrush(
            Color.FromRgb(79, 99, 210), Color.FromRgb(124, 58, 237),
            new Point(0, 0), new Point(1, 0));
        btn.Foreground = Brushes.White; btn.BorderThickness = new Thickness(0);
        btn.Padding = new Thickness(24, 12, 24, 12); btn.FontSize = 14;
        btn.FontWeight = FontWeights.SemiBold; btn.Cursor = Cursors.Hand;
        btn.Effect = new DropShadowEffect
            { Color = Color.FromRgb(94, 106, 210), BlurRadius = 16, ShadowDepth = 0, Opacity = 0.5 };
    }

    private static void StyleGhost(Button btn)
    {
        btn.Background = Brushes.Transparent; btn.Foreground = B("#818CF8");
        btn.BorderBrush = B("#2C3460"); btn.BorderThickness = new Thickness(1.5);
        btn.Padding = new Thickness(20, 11, 20, 11); btn.FontSize = 14; btn.Cursor = Cursors.Hand;
    }
}

// ── Конвертер: непустая строка → Visible ─────────────────────────────────────

internal sealed class StringNotEmptyToVisibilityConverter : System.Windows.Data.IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        => value is string s && !string.IsNullOrEmpty(s) ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        => throw new NotSupportedException();
}
