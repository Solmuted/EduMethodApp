// ─── GamificationToast.xaml.cs ────────────────────────────────────────────────
// Файл: src/Presentation/Controls/GamificationToast.xaml.cs

using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace EduMethodApp.Presentation.Controls;

public partial class GamificationToast : UserControl
{
    private readonly DispatcherTimer _hideTimer;

    public GamificationToast()
    {
        InitializeComponent();

        _hideTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        _hideTimer.Tick += (_, _) =>
        {
            _hideTimer.Stop();
            (Resources["HideAnim"] as System.Windows.Media.Animation.Storyboard)?.Begin();
        };
    }

    /// <summary>Показать Toast. Вызывать из MainWindow в UI-потоке.</summary>
    public void Show(string emoji, string title, string desc)
    {
        EmojiText.Text = emoji;
        TitleText.Text = title;
        DescText.Text  = desc;

        Visibility = Visibility.Visible;
        (Resources["ShowAnim"] as System.Windows.Media.Animation.Storyboard)?.Begin();

        _hideTimer.Stop();
        _hideTimer.Start();
    }

    private void HideAnim_Completed(object? sender, EventArgs e)
    {
        Visibility = Visibility.Collapsed;
    }
}
