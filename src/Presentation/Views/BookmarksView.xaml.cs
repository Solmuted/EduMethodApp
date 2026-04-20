// ─── BookmarksView.xaml.cs ────────────────────────────────────────────────────
// Файл: src/Presentation/Views/BookmarksView.xaml.cs

using System.Windows;
using System.Windows.Controls;
using EduMethodApp.Application.ViewModels;

namespace EduMethodApp.Presentation.Views;

public partial class BookmarksView : UserControl
{
    public BookmarksView() => InitializeComponent();

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is BookmarksContainerViewModel vm)
        {
            vm.Bookmarks.LoadCommand.Execute(null);
            vm.Spaced.LoadCommand.Execute(null);
        }
    }

    private void OnShowBookmarks(object sender, RoutedEventArgs e)
    {
        BookmarksPanel.Visibility = Visibility.Visible;
        SpacedPanel.Visibility    = Visibility.Collapsed;
        BtnBookmarks.Style = (Style)FindResource("PrimaryButton");
        BtnSpaced.Style    = (Style)FindResource("GhostButton");
    }

    private void OnShowSpaced(object sender, RoutedEventArgs e)
    {
        BookmarksPanel.Visibility = Visibility.Collapsed;
        SpacedPanel.Visibility    = Visibility.Visible;
        BtnBookmarks.Style = (Style)FindResource("GhostButton");
        BtnSpaced.Style    = (Style)FindResource("PrimaryButton");
    }
}
