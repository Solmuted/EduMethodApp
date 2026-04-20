using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using EduMethodApp.Application.ViewModels;
using EduMethodApp.Core.Models;
using Microsoft.Extensions.DependencyInjection;

namespace EduMethodApp.Presentation.Views;

public partial class ModulesView : UserControl
{
    public ModulesView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is not ModulesViewModel vm) return;

        vm.SelectModuleCommand = new RelayCommand<Module>(m =>
        {
            if (m is not null) vm.SelectedModule = m;
        });

        vm.SelectSectionCommand = new RelayCommand<Section>(s =>
        {
            if (s is not null) vm.SelectedSection = s;
        });

        vm.StartTestCommand = new RelayCommand<Topic>(topic =>
        {
            if (topic is null) return;
            var testVmFactory = App.Services.GetRequiredService<Func<int, TestViewModel>>();
            var nav           = App.Services.GetRequiredService<INavigationService>();
            nav.NavigateTo(testVmFactory(topic.Id));
        });

        vm.OpenConspectusCommand = new RelayCommand<Topic>(topic =>
        {
            if (topic is null) return;
            TryOpenConspectus(topic);
        });
    }

    // ── Drag & Drop handlers ──────────────────────────────────────────────────

    private static readonly SolidColorBrush _dropActiveBrush =
        new((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#5E6AD2"));
    private static readonly SolidColorBrush _dropActiveBg =
        new((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#0D1230"));

    private bool _isDragging;

    private void DropZone_DragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop)
            ? DragDropEffects.Copy
            : DragDropEffects.None;

        if (!_isDragging && sender is Border b)
        {
            _isDragging = true;
            b.BorderBrush  = _dropActiveBrush;
            b.Background   = _dropActiveBg;

            // Animate border thickness for pulse feel
            b.BorderThickness = new System.Windows.Thickness(2);

            // Swap text/icon to hint user
            if (FindName("DropIcon")     is System.Windows.Controls.TextBlock icon)    icon.Text = "📂";
            if (FindName("DropMainText") is System.Windows.Controls.TextBlock main)    main.Text = "Отпустите файл!";
            if (FindName("DropSubText")  is System.Windows.Controls.TextBlock sub)     sub.Text  = "Файл будет добавлен к модулю";
        }
        e.Handled = true;
    }

    private void DropZone_DragLeave(object sender, DragEventArgs e)
    {
        _isDragging = false;
        ResetDropZone(sender as System.Windows.Controls.Border);
    }

    private void DropZone_Drop(object sender, DragEventArgs e)
    {
        _isDragging = false;
        ResetDropZone(sender as System.Windows.Controls.Border);

        if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;
        var files = (string[])e.Data.GetData(DataFormats.FileDrop);

        if (DataContext is ModulesViewModel vm)
            vm.AddResourcesCommand.Execute(files);
    }

    private void ResetDropZone(System.Windows.Controls.Border? b)
    {
        if (b is null) return;
        b.ClearValue(System.Windows.Controls.Border.BorderBrushProperty);
        b.ClearValue(System.Windows.Controls.Border.BackgroundProperty);
        b.BorderThickness = new System.Windows.Thickness(1.5);

        if (FindName("DropIcon")     is System.Windows.Controls.TextBlock icon)   icon.Text = "📎";
        if (FindName("DropMainText") is System.Windows.Controls.TextBlock main)   main.Text = "Перетащите файлы";
        if (FindName("DropSubText")  is System.Windows.Controls.TextBlock sub)    sub.Text  = "PDF · DOCX · XLSX";
    }

    // ── Открытие конспекта ────────────────────────────────────────────────────
    private static void TryOpenConspectus(Topic topic)
    {
        var folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Conspectuses");

        if (!Directory.Exists(folder))
        {
            NoConspectus(topic.Title, "Папка Conspectuses не найдена рядом с программой.");
            return;
        }

        var files = Directory.GetFiles(folder, "*.docx");

        // 1. Ищем по числу, совпадающему с TopicId в имени файла (01_..., 05_...)
        var match = files.FirstOrDefault(f =>
            Path.GetFileNameWithoutExtension(f)
                .StartsWith(topic.Id.ToString("D2"), StringComparison.OrdinalIgnoreCase));

        // 2. Если не нашли — ищем по ключевым словам из заголовка темы
        if (match is null)
        {
            var words = topic.Title
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Where(w => w.Length > 3)
                .ToArray();

            match = files.FirstOrDefault(f =>
            {
                var name = Path.GetFileNameWithoutExtension(f)
                               .Replace('_', ' ')
                               .ToLowerInvariant();
                return words.Any(w => name.Contains(w.ToLowerInvariant()));
            });
        }

        if (match is null)
        {
            NoConspectus(topic.Title, null);
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo(match) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Не удалось открыть файл:\n{ex.Message}",
                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private static void NoConspectus(string title, string? extra)
    {
        var msg = $"Конспект для темы «{title}» не найден.";
        if (extra is not null) msg += $"\n{extra}";
        else msg += "\nПоложите файл .docx в папку Conspectuses рядом с программой.";

        MessageBox.Show(msg, "Конспект не найден",
                        MessageBoxButton.OK, MessageBoxImage.Information);
    }
}
