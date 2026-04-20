// ─── ExportService.cs ─────────────────────────────────────────────────────────
// Файл: src/Application/Services/ExportService.cs

using System.Globalization;
using System.IO;
using System.Text;
using EduMethodApp.Core.Interfaces;
using EduMethodApp.Core.Models;
using Microsoft.Extensions.Logging;

namespace EduMethodApp.Application.Services;

public sealed class ExportService : IExportService
{
    private readonly ITestService _testSvc;
    private readonly ILogger<ExportService> _logger;

    public ExportService(ITestService testSvc, ILogger<ExportService> logger)
    {
        _testSvc = testSvc;
        _logger  = logger;
    }

    public async Task<string> ExportHistoryToCsvAsync(
        int userId,
        string? path = null,
        CancellationToken ct = default)
    {
        var history = await _testSvc.GetHistoryAsync(userId, ct);

        if (string.IsNullOrWhiteSpace(path))
        {
            var downloads = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var fileName  = $"test_history_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
            path = Path.Combine(downloads, "Downloads", fileName);
        }

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        var sb = new StringBuilder();
        sb.Append('\uFEFF'); // BOM для Excel
        sb.AppendLine("Дата;Тема;Баллы;Максимум;Процент;Результат;Время (с)");

        foreach (var r in history)
        {
            var line = string.Join(";",
                EscapeCsv(r.CompletedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture)),
                EscapeCsv(r.Topic?.Title ?? $"Тема #{r.TopicId}"),
                r.Score.ToString(CultureInfo.InvariantCulture),
                r.MaxScore.ToString(CultureInfo.InvariantCulture),
                r.Percentage.ToString("F1", CultureInfo.InvariantCulture),
                r.IsPassed ? "Зачёт" : "Незачёт",
                r.DurationSeconds.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine(line);
        }

        await File.WriteAllTextAsync(path, sb.ToString(), Encoding.UTF8, ct);
        _logger.LogInformation("Exported {Count} records to {Path}", history.Count, path);
        return path;
    }

    private static string EscapeCsv(string value)
    {
        if (value.Contains(';') || value.Contains('"') || value.Contains('\n'))
            return $"\"{value.Replace("\"", "\"\"")}\"";
        return value;
    }
}
