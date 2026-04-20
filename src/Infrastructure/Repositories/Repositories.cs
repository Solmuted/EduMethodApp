using EduMethodApp.Core.Interfaces;
using EduMethodApp.Core.Models;
using EduMethodApp.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace EduMethodApp.Infrastructure.Repositories;

// ─── Generic Base Repository ──────────────────────────────────────────────────
// Каждый метод создаёт собственный короткоживущий DbContext через фабрику
// и диспозит его по завершении — потокобезопасно при Singleton-репозиториях.

public class Repository<T> : IRepository<T> where T : BaseEntity
{
    protected readonly IDbContextFactory<AppDbContext> _factory;
    protected readonly ILogger<Repository<T>> _logger;

    public Repository(IDbContextFactory<AppDbContext> factory, ILoggerFactory loggerFactory)
    {
        _factory = factory;
        _logger  = loggerFactory.CreateLogger<Repository<T>>();
    }

    public virtual async Task<T?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.Set<T>().FindAsync(new object[] { id }, ct);
    }

    public virtual async Task<IReadOnlyList<T>> GetAllAsync(CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.Set<T>().AsNoTracking().ToListAsync(ct);
    }

    public virtual async Task<T> AddAsync(T entity, CancellationToken ct = default)
    {
        entity.CreatedAt = entity.UpdatedAt = DateTime.Now;
        await using var db = await _factory.CreateDbContextAsync(ct);
        db.Set<T>().Add(entity);
        await db.SaveChangesAsync(ct);
        return entity;
    }

    public virtual async Task UpdateAsync(T entity, CancellationToken ct = default)
    {
        entity.UpdatedAt = DateTime.Now;
        await using var db = await _factory.CreateDbContextAsync(ct);
        db.Set<T>().Update(entity);
        await db.SaveChangesAsync(ct);
    }

    public virtual async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var entity = await db.Set<T>().FindAsync(new object[] { id }, ct);
        if (entity is not null)
        {
            db.Set<T>().Remove(entity);
            await db.SaveChangesAsync(ct);
        }
    }
}

// ─── Module Repository ────────────────────────────────────────────────────────

public class ModuleRepository : Repository<Module>, IModuleRepository
{
    private readonly IMemoryCache _cache;
    private const string CacheKey = "modules:all_with_sections";

    public ModuleRepository(IDbContextFactory<AppDbContext> factory, ILoggerFactory loggerFactory, IMemoryCache cache)
        : base(factory, loggerFactory)
    {
        _cache = cache;
    }

    public async Task<IReadOnlyList<Module>> GetModulesWithSectionsAsync(CancellationToken ct = default)
    {
        if (_cache.TryGetValue(CacheKey, out IReadOnlyList<Module>? cached) && cached is not null)
            return cached;

        await using var db = await _factory.CreateDbContextAsync(ct);
        var modules = await db.Modules
            .Include(m => m.Sections.OrderBy(s => s.OrderIndex))
                .ThenInclude(s => s.Topics.OrderBy(t => t.OrderIndex))
            .Include(m => m.Resources)   // ресурсы модуля (Excel, Word, PDF, ссылки)
            .OrderBy(m => m.OrderIndex)
            .AsNoTracking()
            .ToListAsync(ct);

        _cache.Set(CacheKey, (IReadOnlyList<Module>)modules,
            new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30)
            });

        return modules;
    }

    /// <summary>Инвалидирует кеш модулей. Вызывать после изменения данных модулей.</summary>
    public void InvalidateCache() => _cache.Remove(CacheKey);
}

// ─── Topic Repository ─────────────────────────────────────────────────────────

public class TopicRepository : Repository<Topic>, ITopicRepository
{
    private readonly IMemoryCache _cache;
    private const string AllWithQuestionsCacheKey = "topics:all_with_questions";

    public TopicRepository(IDbContextFactory<AppDbContext> factory, ILoggerFactory loggerFactory, IMemoryCache cache)
        : base(factory, loggerFactory)
    {
        _cache = cache;
    }

    public async Task<Topic?> GetWithQuestionsAsync(int topicId, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.Topics
            .Include(t => t.Questions)
                .ThenInclude(q => q.Answers)
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == topicId, ct);
    }

    public async Task<IReadOnlyList<Topic>> SearchAsync(string query, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.Topics
            .Include(t => t.Section)
                .ThenInclude(s => s.Module)
            .Where(t => t.Title.Contains(query) || t.Content.Contains(query))
            .AsNoTracking()
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Topic>> SearchByIdsAsync(IReadOnlyList<int> ids, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.Topics
            .Include(t => t.Section)
                .ThenInclude(s => s.Module)
            .Where(t => ids.Contains(t.Id))
            .AsNoTracking()
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Topic>> GetAllWithQuestionsAsync(CancellationToken ct = default)
    {
        if (_cache.TryGetValue(AllWithQuestionsCacheKey, out IReadOnlyList<Topic>? cached) && cached is not null)
            return cached;

        await using var db = await _factory.CreateDbContextAsync(ct);
        var topics = await db.Topics
            .Include(t => t.Questions)
            .Include(t => t.Section)
                .ThenInclude(s => s.Module)
            .Where(t => t.Questions.Count > 0)
            .OrderBy(t => t.Section.Module.OrderIndex)
                .ThenBy(t => t.Section.OrderIndex)
                    .ThenBy(t => t.OrderIndex)
            .AsNoTracking()
            .ToListAsync(ct);

        _cache.Set(AllWithQuestionsCacheKey, (IReadOnlyList<Topic>)topics,
            new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30)
            });

        return topics;
    }

    /// <summary>Инвалидирует кеш. Вызывать после изменения тем или вопросов.</summary>
    public void InvalidateCache() => _cache.Remove(AllWithQuestionsCacheKey);
}

// ─── TestResult Repository ────────────────────────────────────────────────────

public class TestResultRepository : Repository<TestResult>, ITestResultRepository
{
    public TestResultRepository(IDbContextFactory<AppDbContext> factory, ILoggerFactory loggerFactory)
        : base(factory, loggerFactory) { }

    /// <summary>
    /// Override AddAsync to safely save TestResult with UserAnswerSelections.
    /// We attach existing Answer/Question/Topic entities by FK only (Unchanged state),
    /// so EF won't try to INSERT rows that already exist in the DB.
    /// </summary>
    public override async Task<TestResult> AddAsync(TestResult result, CancellationToken ct = default)
    {
        var now = DateTime.Now;
        result.CreatedAt = result.UpdatedAt = now;

        await using var db = await _factory.CreateDbContextAsync(ct);

        // Stamp timestamps on child rows (UserAnswerSelection is not BaseEntity — no timestamps)
        foreach (var ua in result.UserAnswers)
            ua.CreatedAt = ua.UpdatedAt = now;

        // Add the aggregate root — EF will cascade-insert UserAnswers and
        // UserAnswerSelections because they are new (no Id yet).
        db.TestResults.Add(result);

        // Detach any navigations that point to already-existing rows
        // (Topic, Question, Answer) so EF doesn't attempt to re-insert them.
        foreach (var ua in result.UserAnswers)
        {
            if (ua.Question is not null)
            {
                db.Entry(ua.Question).State = EntityState.Unchanged;
                foreach (var ans in ua.Question.Answers)
                    db.Entry(ans).State = EntityState.Unchanged;
            }
            foreach (var sel in ua.Selections)
            {
                if (sel.Answer is not null)
                    db.Entry(sel.Answer).State = EntityState.Unchanged;
            }
        }

        if (result.Topic is not null)
            db.Entry(result.Topic).State = EntityState.Unchanged;

        await db.SaveChangesAsync(ct);
        return result;
    }

    public async Task<IReadOnlyList<TestResult>> GetByUserAsync(int userId, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.TestResults
            .Include(r => r.Topic)
            .Include(r => r.UserAnswers).ThenInclude(ua => ua.Question).ThenInclude(q => q.Answers)
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.CompletedAt)
            .AsNoTracking()
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<TestResult>> GetByTopicAsync(int topicId, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.TestResults
            .Where(r => r.TopicId == topicId)
            .OrderByDescending(r => r.CompletedAt)
            .AsNoTracking()
            .ToListAsync(ct);
    }

    public async Task DeleteByUserAsync(int userId, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var results = await db.TestResults
            .Where(r => r.UserId == userId)
            .ToListAsync(ct);
        db.TestResults.RemoveRange(results);
        await db.SaveChangesAsync(ct);
    }
}

// ─── AI Cache Repository ──────────────────────────────────────────────────────

public class AiCacheRepository : IAiCacheRepository
{
    private readonly IDbContextFactory<AppDbContext> _factory;

    public AiCacheRepository(IDbContextFactory<AppDbContext> factory) => _factory = factory;

    public async Task<AiCacheEntry?> GetByHashAsync(string hash, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var entry = await db.AiCache
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.PromptHash == hash, ct);
        return entry is not null && !entry.IsExpired ? entry : null;
    }

    public async Task SetAsync(AiCacheEntry entry, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var existing = await db.AiCache
            .FirstOrDefaultAsync(e => e.PromptHash == entry.PromptHash, ct);
        if (existing is null)
            db.AiCache.Add(entry);
        else
        {
            existing.Response  = entry.Response;
            existing.ExpiresAt = entry.ExpiresAt;
            existing.UpdatedAt = DateTime.Now;
        }
        await db.SaveChangesAsync(ct);
    }

    public async Task CleanupExpiredAsync(CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var expired = await db.AiCache
            .Where(e => e.ExpiresAt < DateTime.Now)
            .ToListAsync(ct);
        db.AiCache.RemoveRange(expired);
        await db.SaveChangesAsync(ct);
    }
}

// ─── ModuleResource Repository ────────────────────────────────────────────────

public class ModuleResourceRepository : IModuleResourceRepository
{
    private readonly IDbContextFactory<AppDbContext> _factory;
    private readonly ILogger<ModuleResourceRepository> _logger;

    public ModuleResourceRepository(
        IDbContextFactory<AppDbContext> factory,
        ILogger<ModuleResourceRepository> logger)
    {
        _factory = factory;
        _logger  = logger;
    }

    public async Task<IReadOnlyList<ModuleResource>> GetByModuleAsync(
        int moduleId, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.Set<ModuleResource>()
            .Where(r => r.ModuleId == moduleId)
            .AsNoTracking()
            .ToListAsync(ct);
    }

    public async Task<ModuleResource> AddAsync(ModuleResource resource, CancellationToken ct = default)
    {
        resource.CreatedAt = resource.UpdatedAt = DateTime.Now;
        await using var db = await _factory.CreateDbContextAsync(ct);
        db.Set<ModuleResource>().Add(resource);
        await db.SaveChangesAsync(ct);
        return resource;
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var entity = await db.Set<ModuleResource>().FindAsync(new object[] { id }, ct);
        if (entity is not null)
        {
            db.Set<ModuleResource>().Remove(entity);
            await db.SaveChangesAsync(ct);
        }
    }
}
