// ─── AppDbContext_Gamification.cs ─────────────────────────────────────────────
// Файл: src/Infrastructure/Data/AppDbContext_Gamification.cs
//
// Partial-часть AppDbContext — добавляет таблицы геймификации.
//
// ❗ В существующем AppDbContext.cs нужно:
//   1. Добавить ключевое слово `partial` к объявлению класса:
//      public partial class AppDbContext : DbContext
//   2. В конце метода OnModelCreating добавить одну строку:
//      ConfigureGamification(mb);

using EduMethodApp.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace EduMethodApp.Infrastructure.Data;

public partial class AppDbContext
{
    // ── DbSets ────────────────────────────────────────────────────────────────
    public DbSet<UserXp>               UserXps               => Set<UserXp>();
    public DbSet<AchievementDefinition> AchievementDefinitions => Set<AchievementDefinition>();
    public DbSet<UserAchievement>      UserAchievements      => Set<UserAchievement>();
    public DbSet<XpEvent>              XpEvents              => Set<XpEvent>();

    // ── Конфигурация (вызывается из OnModelCreating главного контекста) ───────
    private void ConfigureGamification(ModelBuilder mb)
    {
        // ── UserXp ─────────────────────────────────────────────────────────────
        mb.Entity<UserXp>(e =>
        {
            e.ToTable("UserXp");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.UserId).IsUnique();
            e.HasOne(x => x.User)
             .WithMany()
             .HasForeignKey(x => x.UserId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // ── AchievementDefinition ─────────────────────────────────────────────
        mb.Entity<AchievementDefinition>(e =>
        {
            e.ToTable("AchievementDefinitions");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.Key).IsUnique();
            e.Property(x => x.Key).HasMaxLength(64).IsRequired();
            e.Property(x => x.Title).HasMaxLength(128).IsRequired();
            e.Property(x => x.Emoji).HasMaxLength(8);

            // Сидируем все достижения прямо здесь
            e.HasData(SeedAchievements());
        });

        // ── UserAchievement ───────────────────────────────────────────────────
        mb.Entity<UserAchievement>(e =>
        {
            e.ToTable("UserAchievements");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.UserId, x.AchievementDefinitionId }).IsUnique();
            e.HasOne(x => x.User)
             .WithMany()
             .HasForeignKey(x => x.UserId)
             .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Definition)
             .WithMany(d => d.UserAchievements)
             .HasForeignKey(x => x.AchievementDefinitionId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // ── XpEvent ───────────────────────────────────────────────────────────
        mb.Entity<XpEvent>(e =>
        {
            e.ToTable("XpEvents");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.UserId, x.OccurredAt });
            e.HasOne(x => x.User)
             .WithMany()
             .HasForeignKey(x => x.UserId)
             .OnDelete(DeleteBehavior.Cascade);
            e.Property(x => x.Reason).HasMaxLength(64).IsRequired();
            e.Property(x => x.Context).HasMaxLength(256);
        });
    }

    // ─── Seed-данные ─────────────────────────────────────────────────────────

    private static AchievementDefinition[] SeedAchievements() =>
    [
        // ── Первые шаги ───────────────────────────────────────────────────────
        new() { Id =  1, Key = "first_test",     Title = "Первое испытание",  Description = "Пройди свой первый тест",              Emoji = "🎯", XpReward =  20 },
        new() { Id =  2, Key = "first_topic",    Title = "Любопытный ум",     Description = "Открой первую тему",                   Emoji = "📖", XpReward =  15 },
        new() { Id =  3, Key = "first_ace",      Title = "Отличник",          Description = "Сдай тест на 90% и выше",              Emoji = "⭐", XpReward =  40 },

        // ── Прогресс тестов ───────────────────────────────────────────────────
        new() { Id =  4, Key = "tests_5",        Title = "Практикант",        Description = "Пройди 5 тестов",                      Emoji = "📝", XpReward =  30 },
        new() { Id =  5, Key = "tests_25",       Title = "Испытанный боец",   Description = "Пройди 25 тестов",                     Emoji = "🛡️", XpReward =  75 },
        new() { Id =  6, Key = "tests_100",      Title = "Ветеран",           Description = "Пройди 100 тестов",                    Emoji = "🎖️", XpReward = 200 },

        // ── Качество ──────────────────────────────────────────────────────────
        new() { Id =  7, Key = "ace_5",          Title = "Перфекционист",     Description = "Сдай 5 тестов на 90%+",                Emoji = "💎", XpReward =  60 },
        new() { Id =  8, Key = "ace_10",         Title = "Мастер знаний",     Description = "Сдай 10 тестов на 90%+",               Emoji = "👑", XpReward = 100 },

        // ── Чтение тем ────────────────────────────────────────────────────────
        new() { Id =  9, Key = "topics_10",      Title = "Читатель",          Description = "Прочитай 10 тем",                      Emoji = "📚", XpReward =  25 },
        new() { Id = 10, Key = "topics_50",      Title = "Библиотекарь",      Description = "Прочитай 50 тем",                      Emoji = "🗂️", XpReward =  80 },

        // ── Стрики ────────────────────────────────────────────────────────────
        new() { Id = 11, Key = "streak_3",       Title = "На разогреве",      Description = "3 дня активности подряд",              Emoji = "🔥", XpReward =  30 },
        new() { Id = 12, Key = "streak_7",       Title = "Упорный",           Description = "7 дней активности подряд",             Emoji = "💪", XpReward =  75 },
        new() { Id = 13, Key = "streak_30",      Title = "Железная воля",     Description = "30 дней активности подряд",            Emoji = "🗓️", XpReward = 200 },

        // ── XP-вехи ───────────────────────────────────────────────────────────
        new() { Id = 14, Key = "xp_500",         Title = "Первые 500",        Description = "Набери 500 XP",                        Emoji = "✨", XpReward =   0 },
        new() { Id = 15, Key = "xp_5000",        Title = "Тысячник",          Description = "Набери 5000 XP",                       Emoji = "🚀", XpReward =   0 },
        new() { Id = 16, Key = "xp_20000",       Title = "Легенда",           Description = "Набери 20 000 XP",                     Emoji = "🌟", XpReward =   0 },
    ];
}
