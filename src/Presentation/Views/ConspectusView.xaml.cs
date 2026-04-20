using System.Windows;
using System.Windows.Controls;
using EduMethodApp.Application.ViewModels;

namespace EduMethodApp.Presentation.Views;

public partial class ConspectusView : UserControl
{
    public ConspectusView() => InitializeComponent();

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is ConspectusViewModel vm && vm.TotalCount == 0 && !vm.IsBusy)
            vm.LoadCommand.Execute(null);
    }
}
