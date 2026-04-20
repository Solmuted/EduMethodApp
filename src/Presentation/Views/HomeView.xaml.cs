// ─── HomeView.xaml.cs ─────────────────────────────────────────────────────────
// Файл: src/Presentation/Views/HomeView.xaml.cs

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using EduMethodApp.Application.ViewModels;

namespace EduMethodApp.Presentation.Views;

public partial class HomeView : UserControl
{
    public HomeView()
    {
        InitializeComponent();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        // Запускаем плавную анимацию появления Hero-блока
        if (DataContext is HomeViewModel vm)
        {
            PlayEntranceAnimation();
            vm.LoadCommand.Execute(null);
        }
    }

    private void PlayEntranceAnimation()
    {
        // Hero banner: fade-in + slide up
        var heroFade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(450))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        HeroBanner.BeginAnimation(OpacityProperty, heroFade);

        var heroSlide = new DoubleAnimation(20, 0, TimeSpan.FromMilliseconds(450))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        var heroTransform = new System.Windows.Media.TranslateTransform();
        HeroBanner.RenderTransform = heroTransform;
        heroTransform.BeginAnimation(System.Windows.Media.TranslateTransform.YProperty, heroSlide);

        // Stats row: slight delay
        var statsFade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(420))
        {
            BeginTime = TimeSpan.FromMilliseconds(120),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        StatsRow.BeginAnimation(OpacityProperty, statsFade);

        var statsSlide = new DoubleAnimation(16, 0, TimeSpan.FromMilliseconds(420))
        {
            BeginTime = TimeSpan.FromMilliseconds(120),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        var statsTransform = new System.Windows.Media.TranslateTransform();
        StatsRow.RenderTransform = statsTransform;
        statsTransform.BeginAnimation(System.Windows.Media.TranslateTransform.YProperty, statsSlide);
    }
}
