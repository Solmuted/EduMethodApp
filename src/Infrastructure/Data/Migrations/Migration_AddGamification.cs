// ─── Migration: AddGamification ──────────────────────────────────────────────
// Файл: src/Infrastructure/Data/Migrations/AddGamification.cs
//
// Если в проекте используются EF Core миграции — добавить этот файл.
// Если БД пересоздаётся через EnsureCreated() — миграция не нужна,
// таблицы создадутся автоматически из конфигурации в AppDbContext_Gamification.cs.
//
// Для создания миграции через CLI:
//   dotnet ef migrations add AddGamification --project src/Infrastructure --startup-project src/Presentation
//   dotnet ef database update

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduMethodApp.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class AddGamification : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // ── AchievementDefinitions ────────────────────────────────────────────
        migrationBuilder.CreateTable(
            name: "AchievementDefinitions",
            columns: table => new
            {
                Id          = table.Column<int>(nullable: false).Annotation("Sqlite:Autoincrement", true),
                Key         = table.Column<string>(maxLength: 64, nullable: false),
                Title       = table.Column<string>(maxLength: 128, nullable: false),
                Description = table.Column<string>(nullable: false),
                Emoji       = table.Column<string>(maxLength: 8, nullable: false),
                XpReward    = table.Column<int>(nullable: false),
            },
            constraints: table => table.PrimaryKey("PK_AchievementDefinitions", x => x.Id));

        migrationBuilder.CreateIndex(
            name: "IX_AchievementDefinitions_Key",
            table: "AchievementDefinitions",
            column: "Key",
            unique: true);

        // ── UserXp ────────────────────────────────────────────────────────────
        migrationBuilder.CreateTable(
            name: "UserXp",
            columns: table => new
            {
                Id               = table.Column<int>(nullable: false).Annotation("Sqlite:Autoincrement", true),
                UserId           = table.Column<int>(nullable: false),
                TotalXp          = table.Column<int>(nullable: false),
                CurrentStreak    = table.Column<int>(nullable: false),
                MaxStreak        = table.Column<int>(nullable: false),
                LastActivityDate = table.Column<DateTime>(nullable: true),
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UserXp", x => x.Id);
                table.ForeignKey("FK_UserXp_Users_UserId", x => x.UserId,
                    principalTable: "Users", principalColumn: "Id", onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_UserXp_UserId",
            table: "UserXp",
            column: "UserId",
            unique: true);

        // ── UserAchievements ──────────────────────────────────────────────────
        migrationBuilder.CreateTable(
            name: "UserAchievements",
            columns: table => new
            {
                Id                      = table.Column<int>(nullable: false).Annotation("Sqlite:Autoincrement", true),
                UserId                  = table.Column<int>(nullable: false),
                AchievementDefinitionId = table.Column<int>(nullable: false),
                UnlockedAt              = table.Column<DateTime>(nullable: false),
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UserAchievements", x => x.Id);
                table.ForeignKey("FK_UserAchievements_Users_UserId", x => x.UserId,
                    principalTable: "Users", principalColumn: "Id", onDelete: ReferentialAction.Cascade);
                table.ForeignKey("FK_UserAchievements_AchievementDefinitions_AchievementDefinitionId",
                    x => x.AchievementDefinitionId,
                    principalTable: "AchievementDefinitions", principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_UserAchievements_UserId_AchievementDefinitionId",
            table: "UserAchievements",
            columns: ["UserId", "AchievementDefinitionId"],
            unique: true);

        // ── XpEvents ──────────────────────────────────────────────────────────
        migrationBuilder.CreateTable(
            name: "XpEvents",
            columns: table => new
            {
                Id         = table.Column<int>(nullable: false).Annotation("Sqlite:Autoincrement", true),
                UserId     = table.Column<int>(nullable: false),
                Reason     = table.Column<string>(maxLength: 64, nullable: false),
                Context    = table.Column<string>(maxLength: 256, nullable: true),
                Delta      = table.Column<int>(nullable: false),
                OccurredAt = table.Column<DateTime>(nullable: false),
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_XpEvents", x => x.Id);
                table.ForeignKey("FK_XpEvents_Users_UserId", x => x.UserId,
                    principalTable: "Users", principalColumn: "Id", onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_XpEvents_UserId_OccurredAt",
            table: "XpEvents",
            columns: ["UserId", "OccurredAt"]);

        // ── Seed: AchievementDefinitions ──────────────────────────────────────
        migrationBuilder.InsertData("AchievementDefinitions",
            columns: ["Id", "Key", "Title", "Description", "Emoji", "XpReward"],
            values: new object[,]
            {
                {  1, "first_test",  "Первое испытание",  "Пройди свой первый тест",           "🎯",  20 },
                {  2, "first_topic", "Любопытный ум",     "Открой первую тему",                "📖",  15 },
                {  3, "first_ace",   "Отличник",          "Сдай тест на 90% и выше",           "⭐",  40 },
                {  4, "tests_5",     "Практикант",        "Пройди 5 тестов",                   "📝",  30 },
                {  5, "tests_25",    "Испытанный боец",   "Пройди 25 тестов",                  "🛡️",  75 },
                {  6, "tests_100",   "Ветеран",           "Пройди 100 тестов",                 "🎖️", 200 },
                {  7, "ace_5",       "Перфекционист",     "Сдай 5 тестов на 90%+",             "💎",  60 },
                {  8, "ace_10",      "Мастер знаний",     "Сдай 10 тестов на 90%+",            "👑", 100 },
                {  9, "topics_10",   "Читатель",          "Прочитай 10 тем",                   "📚",  25 },
                { 10, "topics_50",   "Библиотекарь",      "Прочитай 50 тем",                   "🗂️",  80 },
                { 11, "streak_3",    "На разогреве",      "3 дня активности подряд",           "🔥",  30 },
                { 12, "streak_7",    "Упорный",           "7 дней активности подряд",          "💪",  75 },
                { 13, "streak_30",   "Железная воля",     "30 дней активности подряд",         "🗓️", 200 },
                { 14, "xp_500",      "Первые 500",        "Набери 500 XP",                     "✨",   0 },
                { 15, "xp_5000",     "Тысячник",          "Набери 5000 XP",                    "🚀",   0 },
                { 16, "xp_20000",    "Легенда",           "Набери 20 000 XP",                  "🌟",   0 },
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("XpEvents");
        migrationBuilder.DropTable("UserAchievements");
        migrationBuilder.DropTable("UserXp");
        migrationBuilder.DropTable("AchievementDefinitions");
    }
}
