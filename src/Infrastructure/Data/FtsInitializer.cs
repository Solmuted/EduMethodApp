using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;

namespace EduMethodApp.Infrastructure.Data;

/// <summary>
/// Создаёт и поддерживает FTS5-таблицу для полнотекстового поиска по топикам.
///
/// Почему не EF.Functions.Match:
///   EF Core SQLite не поддерживает FTS-таблицы как DbSet — маппинга нет.
///   Инициализацию и поиск выполняем через сырой ADO.NET поверх той же БД.
///
/// Схема:
///   topics_fts(rowid, title, content) — виртуальная FTS5-таблица.
///   rowid = Topics.Id, что позволяет делать JOIN с основной таблицей.
///
/// Вызов:
///   Один раз при старте: await FtsInitializer.EnsureAsync(connectionString, logger);
/// </summary>
public static class FtsInitializer
{
    public static async Task EnsureAsync(string connectionString, ILogger logger)
    {
        try
        {
            await using var conn = new SqliteConnection(connectionString);
            await conn.OpenAsync();

            // Создаём FTS5-таблицу, если ещё нет
            await Exec(conn, """
                CREATE VIRTUAL TABLE IF NOT EXISTS topics_fts
                USING fts5(title, content, content='Topics', content_rowid='Id');
                """);

            // Начальная индексация при первом запуске
            await using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "SELECT COUNT(*) FROM topics_fts";
                var count = (long)(await cmd.ExecuteScalarAsync() ?? 0L);
                if (count == 0)
                {
                    await Exec(conn, "INSERT INTO topics_fts(topics_fts) VALUES('rebuild')");
                    logger.LogInformation("FTS5 index built for topics_fts.");
                }
            }

            // Триггеры для автоматической синхронизации при INSERT/UPDATE/DELETE
            await Exec(conn, """
                CREATE TRIGGER IF NOT EXISTS topics_fts_insert
                AFTER INSERT ON Topics BEGIN
                    INSERT INTO topics_fts(rowid, title, content)
                    VALUES (new.Id, new.Title, new.Content);
                END;
                """);
            await Exec(conn, """
                CREATE TRIGGER IF NOT EXISTS topics_fts_delete
                AFTER DELETE ON Topics BEGIN
                    INSERT INTO topics_fts(topics_fts, rowid, title, content)
                    VALUES('delete', old.Id, old.Title, old.Content);
                END;
                """);
            await Exec(conn, """
                CREATE TRIGGER IF NOT EXISTS topics_fts_update
                AFTER UPDATE ON Topics BEGIN
                    INSERT INTO topics_fts(topics_fts, rowid, title, content)
                    VALUES('delete', old.Id, old.Title, old.Content);
                    INSERT INTO topics_fts(rowid, title, content)
                    VALUES (new.Id, new.Title, new.Content);
                END;
                """);

            logger.LogDebug("FTS5 index ready.");
        }
        catch (Exception ex)
        {
            // FTS — оптимизация, не критический путь.
            // При сбое поиск автоматически деградирует до LIKE-запросов.
            logger.LogWarning(ex, "FTS5 initialization failed; search will fall back to LIKE queries.");
        }
    }

    /// <summary>
    /// Полнотекстовый поиск: возвращает Topic.Id в порядке убывания релевантности.
    /// При любой ошибке возвращает пустой список — вызывающий код падает обратно на LIKE.
    /// </summary>
    public static async Task<IReadOnlyList<int>> SearchAsync(
        string connectionString,
        string query,
        int maxResults = 20)
    {
        try
        {
            await using var conn = new SqliteConnection(connectionString);
            await conn.OpenAsync();

            // Экранируем кавычки и пробуем phrase-поиск
            var safe = query.Replace("\"", "\"\"");

            await using var cmd = conn.CreateCommand();
            cmd.CommandText = $"""
                SELECT rowid FROM topics_fts
                WHERE topics_fts MATCH '"{safe}"'
                ORDER BY rank
                LIMIT {maxResults}
                """;

            var ids = new List<int>();
            await using (var r = await cmd.ExecuteReaderAsync())
                while (await r.ReadAsync())
                    ids.Add(r.GetInt32(0));

            // Fallback: prefix-поиск по каждому слову (word*)
            if (ids.Count == 0)
            {
                var prefix = string.Join(" ",
                    query.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                         .Select(w => $"{w.Replace("\"", "\"\"")}*"));

                cmd.CommandText = $"""
                    SELECT rowid FROM topics_fts
                    WHERE topics_fts MATCH '{prefix}'
                    ORDER BY rank
                    LIMIT {maxResults}
                    """;
                await using var r2 = await cmd.ExecuteReaderAsync();
                while (await r2.ReadAsync())
                    ids.Add(r2.GetInt32(0));
            }

            return ids;
        }
        catch
        {
            return Array.Empty<int>();
        }
    }

    private static async Task Exec(SqliteConnection conn, string sql)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        await cmd.ExecuteNonQueryAsync();
    }
}
