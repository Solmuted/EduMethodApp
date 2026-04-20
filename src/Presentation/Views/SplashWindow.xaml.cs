// SplashWindow.xaml.cs
// Файл: src/Presentation/Views/SplashWindow.xaml.cs

using System.Windows;

namespace EduMethodApp.Presentation.Views;

public partial class SplashWindow : Window
{
    // Результат: true = нажата «Начать», false = закрыто/отмена
    public bool StartRequested { get; private set; } = false;

    public SplashWindow()
    {
        InitializeComponent();

        // Перетаскивание окна без рамки
        MouseLeftButtonDown += (_, e) => DragMove();
    }

    private void StartButton_Click(object sender, RoutedEventArgs e)
    {
        StartRequested = true;
        Close();
    }

    private void DevelopersButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new DevelopersWindow { Owner = this };
        dialog.ShowDialog();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        StartRequested = false;
        Close();
    }
}
