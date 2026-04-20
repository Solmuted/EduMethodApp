// Файл: src/Presentation/Views/FlashcardsView.xaml.cs

using System.Windows.Controls;
using EduMethodApp.Application.ViewModels;

namespace EduMethodApp.Presentation.Views;

public partial class FlashcardsView : UserControl
{
    public FlashcardsView(FlashcardsViewModel vm)
    {
        InitializeComponent();
        DataContext = vm;
    }
}
