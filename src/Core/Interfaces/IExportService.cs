// ─── IExportService.cs ────────────────────────────────────────────────────────
// Файл: src/Core/Interfaces/IExportService.cs

namespace EduMethodApp.Core.Interfaces;

public interface IExportService
{
    /// <summary>
    /// Сохраняет историю тестов в CSV-файл и возвращает путь к нему.
    /// Если path не указан, сохраняет в папку «Загрузки».
    /// </summary>
    Task<string> ExportHistoryToCsvAsync(
        int userId,
        string? path = null,
        CancellationToken ct = default);
}
