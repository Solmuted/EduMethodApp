using System.Windows;
using System.Windows.Controls;
using EduMethodApp.Application.ViewModels;

namespace EduMethodApp.Presentation.Views;

public partial class HistoryView : UserControl
{
    public HistoryView() => InitializeComponent();

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is not HistoryViewModel vm) return;

        vm.Results.CollectionChanged += (_, _) => vm.RefreshStats();

        // Диалог подтверждения очистки
        vm.ConfirmClearRequested += OnConfirmClearRequested;

        // NavigateToTestHandler подключается из MainWindow после создания View,
        // поэтому здесь только инициальная загрузка данных
        if (vm.Results.Count == 0 && !vm.IsBusy)
            vm.LoadCommand.Execute(null);
    }

    private bool OnConfirmClearRequested()
    {
        var result = MessageBox.Show(
            "Вы уверены, что хотите удалить всю историю тестирования?\nЭто действие нельзя отменить.",
            "Очистить историю",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning,
            MessageBoxResult.No);
        return result == MessageBoxResult.Yes;
    }
}
