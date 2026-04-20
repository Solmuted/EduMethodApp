// ─── UserFeaturesService.cs ───────────────────────────────────────────────────
// Файл: src/Infrastructure/UserFeaturesService.cs
//
// Закладки и заметки к темам.
// Хранит данные в %LOCALAPPDATA%\EduMethodApp\features.json.
// Никаких миграций БД не требует.

using System.Collections.Concurrent;
using System.IO;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace EduMethodApp.Infrastructure;

// ── Интерфейс ─────────────────────────────────────────────────────────────────

public interface IUserFeaturesService
{
    // Закладки
    bool IsBookmarked(int userId, int topicId);
    void SetBookmark(int userId, int topicId, bool value);
    IReadOnlyList<int> GetBookmarkedTopicIds(int userId);

    // Заметки
    string? GetNote(int userId, int topicId);
    void SaveNote(int userId, int topicId, string? text);
    IReadOnlyDictionary<int, string> GetAllNotes(int userId);
}

// ── Реализация ────────────────────────────────────────────────────────────────

public sealed class UserFeaturesService : IUserFeaturesService
{
    private readonly ILogger<UserFeaturesService> _logger;
    private readonly string _filePath;
    private static readonly JsonSerializerOptions _jsonOpts = new() { WriteIndented = true };

    // userId → FeaturesData
    private readonly ConcurrentDictionary<int, FeaturesData> _data = new();

    public UserFeaturesService(ILogger<UserFeaturesService> logger)
    {
        _logger = logger;
        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "EduMethodApp");
        Directory.CreateDirectory(dir);
        _filePath = Path.Combine(dir, "features.json");
        Load();
    }

    // ── Закладки ──────────────────────────────────────────────────────────────

    public bool IsBookmarked(int userId, int topicId)
        => GetData(userId).Bookmarks.Contains(topicId);

    public void SetBookmark(int userId, int topicId, bool value)
    {
        var data = GetData(userId);
        lock (data)
        {
            bool changed = value ? data.Bookmarks.Add(topicId) : data.Bookmarks.Remove(topicId);
            if (changed) Save();
        }
    }

    public IReadOnlyList<int> GetBookmarkedTopicIds(int userId)
    {
        var data = GetData(userId);
        lock (data) { return data.Bookmarks.OrderBy(x => x).ToList(); }
    }

    // ── Заметки ───────────────────────────────────────────────────────────────

    public string? GetNote(int userId, int topicId)
    {
        var data = GetData(userId);
        lock (data)
        {
            data.Notes.TryGetValue(topicId, out var note);
            return string.IsNullOrWhiteSpace(note) ? null : note;
        }
    }

    public void SaveNote(int userId, int topicId, string? text)
    {
        var data = GetData(userId);
        lock (data)
        {
            if (string.IsNullOrWhiteSpace(text))
                data.Notes.Remove(topicId);
            else
                data.Notes[topicId] = text.Trim();
            Save();
        }
    }

    public IReadOnlyDictionary<int, string> GetAllNotes(int userId)
    {
        var data = GetData(userId);
        lock (data) { return new Dictionary<int, string>(data.Notes); }
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private FeaturesData GetData(int userId)
        => _data.GetOrAdd(userId, _ => new FeaturesData());

    // ── Persistence ───────────────────────────────────────────────────────────

    private void Load()
    {
        try
        {
            if (!File.Exists(_filePath)) return;
            var json = File.ReadAllText(_filePath);
            var raw = JsonSerializer.Deserialize<Dictionary<int, FeaturesDataDto>>(json);
            if (raw is null) return;
            foreach (var (uid, dto) in raw)
            {
                _data[uid] = new FeaturesData
                {
                    Bookmarks = new HashSet<int>(dto.Bookmarks ?? []),
                    Notes     = new Dictionary<int, string>(dto.Notes ?? [])
                };
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to load user features, starting fresh.");
        }
    }

    private void Save()
    {
        try
        {
            var snapshot = _data.ToDictionary(
                kv => kv.Key,
                kv =>
                {
                    lock (kv.Value)
                    {
                        return new FeaturesDataDto
                        {
                            Bookmarks = kv.Value.Bookmarks.ToList(),
                            Notes     = new Dictionary<int, string>(kv.Value.Notes)
                        };
                    }
                });
            var json = JsonSerializer.Serialize(snapshot, _jsonOpts);
            File.WriteAllText(_filePath, json);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to save user features.");
        }
    }

    // ── Internal types ────────────────────────────────────────────────────────

    private sealed class FeaturesData
    {
        public HashSet<int>           Bookmarks { get; set; } = [];
        public Dictionary<int, string> Notes    { get; set; } = [];
    }

    private sealed class FeaturesDataDto
    {
        public List<int>?                    Bookmarks { get; set; }
        public Dictionary<int, string>? Notes     { get; set; }
    }
}
