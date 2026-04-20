// ─── ReadingProgressService.cs ────────────────────────────────────────────────
// Файл: src/Infrastructure/ReadingProgressService.cs
//
// Хранит прогресс в %LOCALAPPDATA%\EduMethodApp\progress.json.
// Формат v2: { "userId": { "topicId": "2026-04-19T10:30:00Z" } }
// Обратно совместим с форматом v1: { "userId": [topicId, ...] }
// — при чтении v1 timestamp проставляется как DateTime.MinValue.

using System.Collections.Concurrent;
using System.IO;
using System.Text.Json;
using EduMethodApp.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace EduMethodApp.Application.Services;

public sealed class ReadingProgressService : IReadingProgressService
{
    // userId → { topicId → lastReadAt }
    private readonly ConcurrentDictionary<int, Dictionary<int, DateTime>> _data = new();
    private readonly string _filePath;
    private readonly ILogger<ReadingProgressService> _logger;
    private static readonly JsonSerializerOptions _jsonOpts = new() { WriteIndented = false };

    public ReadingProgressService(ILogger<ReadingProgressService> logger)
    {
        _logger = logger;
        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "EduMethodApp");
        Directory.CreateDirectory(dir);
        _filePath = Path.Combine(dir, "progress.json");
        Load();
    }

    // ── Public API ────────────────────────────────────────────────────────────

    public void MarkRead(int userId, int topicId)
    {
        var dict = _data.GetOrAdd(userId, _ => new Dictionary<int, DateTime>());
        lock (dict)
        {
            dict[topicId] = DateTime.UtcNow;
            Save();
        }
    }

    public bool IsRead(int userId, int topicId)
        => _data.TryGetValue(userId, out var d) && d.ContainsKey(topicId);

    public int CountRead(int userId, IEnumerable<int> topicIds)
    {
        if (!_data.TryGetValue(userId, out var d)) return 0;
        return topicIds.Count(id => d.ContainsKey(id));
    }

    public double GetModuleProgress(int userId, IEnumerable<int> allTopicIds)
    {
        var list = allTopicIds.ToList();
        if (list.Count == 0) return 0;
        return (double)CountRead(userId, list) / list.Count * 100.0;
    }

    public IReadOnlySet<int> GetReadTopics(int userId)
    {
        return _data.TryGetValue(userId, out var d)
            ? (IReadOnlySet<int>)new HashSet<int>(d.Keys)
            : new HashSet<int>();
    }

    public void Reset(int userId)
    {
        _data.TryRemove(userId, out _);
        Save();
    }

    public DateTime? GetLastReadAt(int userId, int topicId)
    {
        if (!_data.TryGetValue(userId, out var d)) return null;
        if (!d.TryGetValue(topicId, out var ts)) return null;
        // MinValue — запись из формата v1 (без точного времени)
        return ts == DateTime.MinValue ? null : ts;
    }

    public IReadOnlyList<int> GetStaleTopics(int userId, IEnumerable<int> allTopicIds, int daysAgo = 7)
    {
        var threshold = DateTime.UtcNow.AddDays(-daysAgo);
        _data.TryGetValue(userId, out var d);

        return allTopicIds.Where(id =>
        {
            // Тема никогда не открывалась → stale
            if (d is null || !d.TryGetValue(id, out var ts)) return true;
            // Тема была прочитана, но давно
            return ts != DateTime.MinValue && ts < threshold;
        }).ToList();
    }

    // ── Persistence ───────────────────────────────────────────────────────────

    private void Load()
    {
        try
        {
            if (!File.Exists(_filePath)) return;
            var json = File.ReadAllText(_filePath);
            using var doc = JsonDocument.Parse(json);

            foreach (var userProp in doc.RootElement.EnumerateObject())
            {
                if (!int.TryParse(userProp.Name, out int uid)) continue;
                var dict = new Dictionary<int, DateTime>();

                if (userProp.Value.ValueKind == JsonValueKind.Array)
                {
                    // Формат v1: [topicId, ...]
                    foreach (var el in userProp.Value.EnumerateArray())
                    {
                        if (el.TryGetInt32(out int tid))
                            dict[tid] = DateTime.MinValue; // без точного timestamp
                    }
                }
                else if (userProp.Value.ValueKind == JsonValueKind.Object)
                {
                    // Формат v2: { "topicId": "ISO8601" }
                    foreach (var topicProp in userProp.Value.EnumerateObject())
                    {
                        if (!int.TryParse(topicProp.Name, out int tid)) continue;
                        var ts = topicProp.Value.ValueKind == JsonValueKind.String
                            && DateTime.TryParse(topicProp.Value.GetString(), out var dt)
                            ? dt.ToUniversalTime()
                            : DateTime.MinValue;
                        dict[tid] = ts;
                    }
                }

                _data[uid] = dict;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to load reading progress, starting fresh.");
        }
    }

    private void Save()
    {
        try
        {
            // Сериализуем как v2: { userId: { topicId: "ISO" } }
            var snapshot = new Dictionary<string, Dictionary<string, string>>();
            foreach (var (uid, dict) in _data)
            {
                lock (dict)
                {
                    snapshot[uid.ToString()] = dict.ToDictionary(
                        kv => kv.Key.ToString(),
                        kv => kv.Value == DateTime.MinValue
                            ? "0001-01-01T00:00:00Z"
                            : kv.Value.ToString("O"));
                }
            }
            var json = JsonSerializer.Serialize(snapshot, _jsonOpts);
            File.WriteAllText(_filePath, json);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to save reading progress.");
        }
    }
}
