using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using EduMethodApp.Application.ViewModels;

namespace EduMethodApp.Presentation.Views;

public partial class AiTutorView : UserControl
{
    public AiTutorView() => InitializeComponent();

    protected override void OnInitialized(EventArgs e)
    {
        base.OnInitialized(e);
        if (DataContext is AiTutorViewModel vm)
        {
            vm.Messages.CollectionChanged += (_, _) =>
                Dispatcher.InvokeAsync(() => Scroll.ScrollToBottom());
        }
    }

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && !Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
        {
            if (DataContext is AiTutorViewModel vm)
                vm.SendCommand.Execute(null);
            e.Handled = true;
        }
    }

    private void OnModeTopicKeyDown(object sender, KeyEventArgs e)
    {
        if (DataContext is not AiTutorViewModel vm) return;

        if (e.Key == Key.Enter && !Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
        {
            if (vm.RunModeCommand?.CanExecute(null) == true)
                vm.RunModeCommand.Execute(null);
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            vm.CancelModeCommand?.Execute(null);
            e.Handled = true;
        }
    }
}
