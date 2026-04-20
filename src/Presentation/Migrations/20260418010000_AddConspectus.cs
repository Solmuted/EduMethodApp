using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable enable

namespace EduMethodApp.Presentation.Migrations
{
    /// <inheritdoc />
    public partial class AddConspectus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Conspectuses",
                columns: table => new
                {
                    Id           = table.Column<int>(nullable: false).Annotation("Sqlite:Autoincrement", true),
                    Title        = table.Column<string>(maxLength: 300, nullable: false),
                    Description  = table.Column<string>(nullable: false, defaultValue: ""),
                    FilePath     = table.Column<string>(maxLength: 1000, nullable: false, defaultValue: ""),
                    IconEmoji    = table.Column<string>(nullable: false, defaultValue: "📄"),
                    ModuleId     = table.Column<int>(nullable: false),
                    TopicId      = table.Column<int>(nullable: true),
                    DownloadCount = table.Column<int>(nullable: false, defaultValue: 0),
                    CreatedAt    = table.Column<DateTime>(nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Conspectuses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Conspectuses_Modules_ModuleId",
                        column: x => x.ModuleId,
                        principalTable: "Modules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Conspectuses_Topics_TopicId",
                        column: x => x.TopicId,
                        principalTable: "Topics",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Conspectuses_ModuleId",
                table: "Conspectuses",
                column: "ModuleId");

            migrationBuilder.CreateIndex(
                name: "IX_Conspectuses_TopicId",
                table: "Conspectuses",
                column: "TopicId");

            // ── Seed данных ───────────────────────────────────────────────────
            // Вставляем 15 конспектов напрямую через SQL для совместимости
            var seeds = new (int id, int modId, int? topId, int dlCount, string date, string emoji, string title, string desc)[]
            {
                (1,  1, 1,  47, "2025-09-01", "📝", "Алгоритмизация и структуры данных",           "Понятие алгоритма, блок-схемы, псевдокод. Основные структуры данных: массивы, стек, очередь, список."),
                (2,  1, 4,  62, "2025-09-05", "🏗️", "Объектно-ориентированное программирование (ООП)", "Четыре принципа ООП: инкапсуляция, наследование, полиморфизм, абстракция. Примеры на C#."),
                (3,  1, 7,  38, "2025-09-12", "⚡", "Асинхронное программирование в C#",             "Task, async/await, CancellationToken, параллельные задачи. Типичные ошибки."),
                (4,  1, 8,  55, "2025-09-18", "🔧", "Принципы SOLID и паттерны проектирования",      "SOLID по примерам. Creational, Structural, Behavioral паттерны."),
                (5,  2, 10, 71, "2025-09-03", "🗄️", "Реляционные базы данных и нормализация",        "Реляционная модель, ключи, нормальные формы (1НФ–3НФ), связи между таблицами."),
                (6,  2, 11, 83, "2025-09-08", "📊", "SQL: DDL и DML — полный справочник",            "CREATE/ALTER/DROP, SELECT с JOIN, агрегаты, GROUP BY, HAVING, CTE, оконные функции."),
                (7,  2, 13, 44, "2025-09-20", "🔄", "Entity Framework Core: Code First",             "DbContext, миграции, CRUD, Include/ThenInclude, AsNoTracking, транзакции."),
                (8,  3, 14, 29, "2025-10-01", "🌐", "HTML5 и CSS3: семантика и адаптивность",        "Семантические теги, Flexbox, Grid, медиа-запросы, CSS-переменные, анимации."),
                (9,  3, 15, 51, "2025-10-07", "🟨", "JavaScript: современный синтаксис ES2022+",     "let/const, деструктуризация, spread, Promise, async/await, модули, классы."),
                (10, 3, 16, 36, "2025-10-14", "🔌", "ASP.NET Core Minimal API и REST",               "Routing, middleware, DI, контроллеры, Swagger, CORS, аутентификация JWT."),
                (11, 4, 17, 22, "2025-10-05", "🖥️", "Операционные системы: процессы и память",      "Управление процессами, планировщики, виртуальная память, файловые системы."),
                (12, 4, 18, 41, "2025-10-11", "🌍", "Компьютерные сети: модель OSI и TCP/IP",        "Уровни OSI, протоколы TCP/UDP/IP, DNS, HTTP/HTTPS, порты, маршрутизация."),
                (13, 5, 19, 67, "2025-10-03", "🌿", "Git: контроль версий от основ до Git Flow",     "Базовые команды, ветки, merge/rebase, стратегии ветвления, .gitignore."),
                (14, 5, 20, 33, "2025-10-09", "🧪", "Тестирование ПО: xUnit, Moq, AAA",              "Пирамида тестирования, unit/integration/e2e тесты, xUnit, Moq, FluentAssertions."),
                (15, 5, 21, 58, "2025-10-16", "🐳", "Docker и CI/CD: контейнеризация проекта",       "Dockerfile, docker-compose, volumes, networks, GitHub Actions / GitLab CI."),
            };

            foreach (var s in seeds)
            {
                migrationBuilder.InsertData(
                    table: "Conspectuses",
                    columns: new[] { "Id", "ModuleId", "TopicId", "DownloadCount", "CreatedAt", "IconEmoji", "Title", "Description", "FilePath" },
                    values: new object[] { s.id, s.modId, (object?)s.topId ?? DBNull.Value, s.dlCount, DateTime.Parse(s.date), s.emoji, s.title, s.desc, "" });
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "Conspectuses");
        }
    }
}
