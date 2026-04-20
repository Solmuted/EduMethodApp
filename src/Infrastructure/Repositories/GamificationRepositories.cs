// ─── GamificationRepositories.cs ─────────────────────────────────────────────
// Файл: src/Infrastructure/Repositories/GamificationRepositories.cs
//
// Добавить в проект. Использует IDbContextFactory<AppDbContext>
// (тот же паттерн, что уже применён во всех существующих репозиториях).

using EduMethodApp.Core.Interfaces;
using EduMethodApp.Core.Models;
using EduMethodApp.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EduMethodApp.Infrastructure.Repositories;

// ─── UserXpRepository ─────────────────────────────────────────────────────────

public class UserXpRepository : IUserXpRepository
{
    private readonly IDbContextFactory<AppDbContext> _factory;
    public UserXpRepository(IDbContextFactory<AppDbContext> factory) => _factory = factory;

    public async Task<UserXp?> GetByUserAsync(int userId, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.UserXps.FirstOrDefaultAsync(x => x.UserId == userId, ct);
    }

    public async Task<UserXp> UpsertAsync(UserXp entity, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var existing = await db.UserXps.FirstOrDefaultAsync(x => x.UserId == entity.UserId, ct);
        if (existing is null)
        {
            db.UserXps.Add(entity);
        }
        else
        {
            existing.TotalXp          = entity.TotalXp;
            existing.CurrentStreak    = entity.CurrentStreak;
            existing.MaxStreak        = entity.MaxStreak;
            existing.LastActivityDate = entity.LastActivityDate;
            db.UserXps.Update(existing);
        }
        await db.SaveChangesAsync(ct);
        return existing ?? entity;
    }
}

// ─── AchievementRepository ────────────────────────────────────────────────────

public class AchievementRepository : IAchievementRepository
{
    private readonly IDbContextFactory<AppDbContext> _factory;
    public AchievementRepository(IDbContextFactory<AppDbContext> factory) => _factory = factory;

    public async Task<IReadOnlyList<AchievementDefinition>> GetAllDefinitionsAsync(CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.AchievementDefinitions.OrderBy(d => d.Id).ToListAsync(ct);
    }

    public async Task<AchievementDefinition?> GetDefinitionByKeyAsync(string key, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.AchievementDefinitions.FirstOrDefaultAsync(d => d.Key == key, ct);
    }

    public async Task<IReadOnlyList<UserAchievement>> GetUserAchievementsAsync(int userId, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.UserAchievements
            .Include(a => a.Definition)
            .Where(a => a.UserId == userId)
            .OrderByDescending(a => a.UnlockedAt)
            .ToListAsync(ct);
    }

    public async Task<bool> HasUserAchievementAsync(int userId, string key, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.UserAchievements
            .AnyAsync(a => a.UserId == userId && a.Definition.Key == key, ct);
    }

    public async Task<UserAchievement> GrantAsync(int userId, int definitionId, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var entry = new UserAchievement
        {
            UserId                 = userId,
            AchievementDefinitionId = definitionId,
            UnlockedAt             = DateTime.UtcNow,
        };
        db.UserAchievements.Add(entry);
        await db.SaveChangesAsync(ct);
        return entry;
    }
}

// ─── XpEventRepository ────────────────────────────────────────────────────────

public class XpEventRepository : IXpEventRepository
{
    private readonly IDbContextFactory<AppDbContext> _factory;
    public XpEventRepository(IDbContextFactory<AppDbContext> factory) => _factory = factory;

    public async Task AddAsync(XpEvent xpEvent, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        db.XpEvents.Add(xpEvent);
        await db.SaveChangesAsync(ct);
    }

    public async Task<int> CountByReasonAsync(int userId, string reason, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.XpEvents.CountAsync(e => e.UserId == userId && e.Reason == reason, ct);
    }
}
