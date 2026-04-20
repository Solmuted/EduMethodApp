using System.IO;
using EduMethodApp.Core.Enums;
using EduMethodApp.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace EduMethodApp.Application.Services;

/// <summary>
/// Тема приложения с сохранением в файл между запусками.
/// Файл: %LOCALAPPDATA%\EduMethodApp\theme.txt
/// </summary>
public sealed class ThemeService : IThemeService
{
    private AppTheme _current;
    private readonly string _filePath;
    private readonly ILogger<ThemeService> _logger;

    public AppTheme CurrentTheme => _current;
    public event EventHandler<AppTheme>? ThemeChanged;

    public ThemeService(ILogger<ThemeService> logger)
    {
        _logger = logger;
        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "EduMethodApp");
        Directory.CreateDirectory(dir);
        _filePath = Path.Combine(dir, "theme.txt");
        _current = Load();
    }

    public void SetTheme(AppTheme theme)
    {
        if (_current == theme) return;
        _current = theme;
        Save(theme);
        ThemeChanged?.Invoke(this, theme);
    }

    private AppTheme Load()
    {
        try
        {
            if (!File.Exists(_filePath)) return AppTheme.Light;
            var text = File.ReadAllText(_filePath).Trim();
            return Enum.TryParse<AppTheme>(text, out var parsed) ? parsed : AppTheme.Light;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to load theme setting, using Light.");
            return AppTheme.Light;
        }
    }

    private void Save(AppTheme theme)
    {
        try { File.WriteAllText(_filePath, theme.ToString()); }
        catch (Exception ex) { _logger.LogWarning(ex, "Failed to save theme setting."); }
    }
}
