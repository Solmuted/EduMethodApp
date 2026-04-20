using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using EduMethodApp.Application.ViewModels;

namespace EduMethodApp.Presentation.Views;

public partial class TestView : UserControl
{
    public TestView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        PreviewKeyDown += OnKeyDown;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is TestViewModel vm)
            vm.LoadCommand.Execute(null);
        // Фокус на UserControl для приёма клавиш
        Focus();
    }

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (DataContext is not TestViewModel vm) return;
        if (!vm.IsInProgress) return;

        var q = vm.CurrentQuestion;
        if (q is null) return;

        switch (e.Key)
        {
            // 1-4 выбирают ответ
            case Key.D1: case Key.NumPad1: SelectAnswer(q, 0); e.Handled = true; break;
            case Key.D2: case Key.NumPad2: SelectAnswer(q, 1); e.Handled = true; break;
            case Key.D3: case Key.NumPad3: SelectAnswer(q, 2); e.Handled = true; break;
            case Key.D4: case Key.NumPad4: SelectAnswer(q, 3); e.Handled = true; break;

            // Стрелки — вперёд/назад
            case Key.Right:
            case Key.Down:
                if (vm.NextCommand.CanExecute(null))
                    vm.NextCommand.Execute(null);
                e.Handled = true;
                break;

            case Key.Left:
            case Key.Up:
                if (vm.PreviousCommand.CanExecute(null))
                    vm.PreviousCommand.Execute(null);
                e.Handled = true;
                break;

            // Enter — завершить тест (только если нажат с Shift, чтобы не сработало случайно)
            case Key.Enter when Keyboard.Modifiers == ModifierKeys.Shift:
                if (vm.SubmitCommand.CanExecute(null))
                    vm.SubmitCommand.Execute(null);
                e.Handled = true;
                break;
        }
    }

    private static void SelectAnswer(QuestionViewModel q, int index)
    {
        if (index < q.Answers.Count)
            q.Answers[index].SelectCommand.Execute(null);
    }
}
