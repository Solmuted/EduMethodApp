using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduMethodApp.Presentation.Migrations
{
    /// <inheritdoc />
    public partial class AddModuleResourcesAndNormalizeAnswers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ── ModuleResources ───────────────────────────────────────────────
            migrationBuilder.CreateTable(
                name: "ModuleResources",
                columns: table => new
                {
                    Id        = table.Column<int>(type: "INTEGER", nullable: false)
                                    .Annotation("Sqlite:Autoincrement", true),
                    ModuleId  = table.Column<int>(type: "INTEGER", nullable: false),
                    Label     = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Type      = table.Column<int>(type: "INTEGER", nullable: false),
                    FilePath  = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ModuleResources", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ModuleResources_Modules_ModuleId",
                        column: x => x.ModuleId,
                        principalTable: "Modules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ModuleResources_ModuleId",
                table: "ModuleResources",
                column: "ModuleId");

            // ── UserAnswerSelections ──────────────────────────────────────────
            migrationBuilder.CreateTable(
                name: "UserAnswerSelections",
                columns: table => new
                {
                    Id            = table.Column<int>(type: "INTEGER", nullable: false)
                                        .Annotation("Sqlite:Autoincrement", true),
                    UserAnswerId  = table.Column<int>(type: "INTEGER", nullable: false),
                    AnswerId      = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserAnswerSelections", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserAnswerSelections_UserAnswers_UserAnswerId",
                        column: x => x.UserAnswerId,
                        principalTable: "UserAnswers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_UserAnswerSelections_Answers_AnswerId",
                        column: x => x.AnswerId,
                        principalTable: "Answers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_UserAnswerSelections_UserAnswerId",
                table: "UserAnswerSelections",
                column: "UserAnswerId");

            migrationBuilder.CreateIndex(
                name: "IX_UserAnswerSelections_AnswerId",
                table: "UserAnswerSelections",
                column: "AnswerId");

            // ── Переносим данные из SelectedAnswerIds → UserAnswerSelections ──
            // Для существующих записей: парсим CSV-строку и создаём строки в новой таблице.
            // Если таблица пустая (свежая БД) — ничего не делаем.
            migrationBuilder.Sql(@"
                INSERT INTO UserAnswerSelections (UserAnswerId, AnswerId)
                SELECT ua.Id, CAST(TRIM(value) AS INTEGER)
                FROM UserAnswers ua
                JOIN json_each('[' || REPLACE(ua.SelectedAnswerIds, ',', ',') || ']') j
                     ON TRIM(j.value) != ''
                WHERE ua.SelectedAnswerIds IS NOT NULL
                  AND ua.SelectedAnswerIds != '';
            ");

            // ── Удаляем старую CSV-колонку ────────────────────────────────────
            // SQLite не поддерживает DROP COLUMN до версии 3.35,
            // поэтому просто обнуляем — EF Core помечает её [NotMapped].
            migrationBuilder.Sql(
                "UPDATE UserAnswers SET SelectedAnswerIds = '' WHERE 1=1;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "ModuleResources");
            migrationBuilder.DropTable(name: "UserAnswerSelections");
        }
    }
}
