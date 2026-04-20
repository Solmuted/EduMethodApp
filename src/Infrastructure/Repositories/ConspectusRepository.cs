using EduMethodApp.Core.Interfaces;
using EduMethodApp.Core.Models;
using EduMethodApp.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EduMethodApp.Infrastructure.Repositories;

public class ConspectusRepository : IConspectusRepository
{
    private readonly IDbContextFactory<AppDbContext> _factory;

    public ConspectusRepository(IDbContextFactory<AppDbContext> factory)
        => _factory = factory;

    private static IQueryable<Conspectus> WithIncludes(AppDbContext db)
        => db.Conspectuses
             .Include(c => c.Module)
             .Include(c => c.Topic)
             .AsNoTracking();

    public async Task<IReadOnlyList<Conspectus>> GetAllAsync(CancellationToken ct = default)
    {
        await using var db = _factory.CreateDbContext();
        return await WithIncludes(db)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Conspectus>> SearchAsync(string query, CancellationToken ct = default)
    {
        await using var db = _factory.CreateDbContext();
        return await WithIncludes(db)
            .Where(c => c.Title.Contains(query)
                     || c.Description.Contains(query)
                     || c.Module.Title.Contains(query))
            .OrderByDescending(c => c.DownloadCount)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Conspectus>> GetByModuleAsync(int moduleId, CancellationToken ct = default)
    {
        await using var db = _factory.CreateDbContext();
        return await WithIncludes(db)
            .Where(c => c.ModuleId == moduleId)
            .OrderByDescending(c => c.DownloadCount)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Conspectus>> GetByTopicAsync(int topicId, CancellationToken ct = default)
    {
        await using var db = _factory.CreateDbContext();
        return await WithIncludes(db)
            .Where(c => c.TopicId == topicId)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Conspectus>> GetTopPopularAsync(int count = 5, CancellationToken ct = default)
    {
        await using var db = _factory.CreateDbContext();
        return await WithIncludes(db)
            .OrderByDescending(c => c.DownloadCount)
            .Take(count)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Conspectus>> GetNewestAsync(int count = 5, CancellationToken ct = default)
    {
        await using var db = _factory.CreateDbContext();
        return await WithIncludes(db)
            .OrderByDescending(c => c.CreatedAt)
            .Take(count)
            .ToListAsync(ct);
    }

    public async Task IncrementDownloadAsync(int id, CancellationToken ct = default)
    {
        await using var db = _factory.CreateDbContext();
        await db.Conspectuses
            .Where(c => c.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.DownloadCount, c => c.DownloadCount + 1), ct);
    }
}
