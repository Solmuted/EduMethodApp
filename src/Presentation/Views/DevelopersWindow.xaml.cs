// DevelopersWindow.xaml.cs
// Файл: src/Presentation/Views/DevelopersWindow.xaml.cs

using System.Windows;

namespace EduMethodApp.Presentation.Views;

/// <summary>
/// Простая модель данных для карточки разработчика.
/// Замените значения на реальные имена и роли.
/// </summary>
public class DeveloperInfo
{
    public string Initials { get; set; } = "";
    public string Name     { get; set; } = "";
    public string Role     { get; set; } = "";
}

public partial class DevelopersWindow : Window
{
    public DevelopersWindow()
    {
        InitializeComponent();

        // Перетаскивание безрамочного окна
        MouseLeftButtonDown += (_, _) => DragMove();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
}
