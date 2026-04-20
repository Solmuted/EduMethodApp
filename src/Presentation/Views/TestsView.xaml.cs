using System.Windows;
using System.Windows.Controls;
using EduMethodApp.Application.ViewModels;

namespace EduMethodApp.Presentation.Views;

public partial class TestsView : UserControl
{
    public TestsView() => InitializeComponent();

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is TestsViewModel vm && vm.Groups.Count == 0 && !vm.IsBusy)
            vm.LoadCommand.Execute(null);
    }
}
