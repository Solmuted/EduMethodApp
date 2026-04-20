// Файл: src/Infrastructure/AI/AiService_DbContext_Hint.cs
// ═══════════════════════════════════════════════════════════════════════════════
// ИНСТРУКЦИЯ по регистрации в ServiceRegistration.cs и AppDbContext.cs
// ═══════════════════════════════════════════════════════════════════════════════

/*

─── 1. AppDbContext.cs ─────────────────────────────────────────────────────────

Добавьте DbSet для новой сущности Flashcard:

    public DbSet<Flashcard> Flashcards { get; set; }

В OnModelCreating добавьте:

    modelBuilder.Entity<Flashcard>(e =>
    {
        e.HasKey(f => f.Id);
        e.Property(f => f.Question).IsRequired().HasMaxLength(1000);
        e.Property(f => f.Answer).IsRequired().HasMaxLength(2000);
        e.HasOne(f => f.Topic)
         .WithMany()
         .HasForeignKey(f => f.TopicId)
         .OnDelete(DeleteBehavior.Cascade);
    });


─── 2. ServiceRegistration.cs ──────────────────────────────────────────────────

В методе AddApplicationServices добавьте регистрацию новых ViewModels:

    services.AddTransient<FlashcardsViewModel>();
    services.AddTransient<AdaptiveTestViewModel>();


─── 3. Migrations ──────────────────────────────────────────────────────────────

Создайте новую миграцию (или добавьте в существующий Migration файл):

    migrationBuilder.CreateTable(
        name: "Flashcards",
        columns: table => new
        {
            Id          = table.Column<int>(nullable: false)
                               .Annotation("Sqlite:Autoincrement", true),
            TopicId     = table.Column<int>(nullable: false),
            Question    = table.Column<string>(maxLength: 1000, nullable: false),
            Answer      = table.Column<string>(maxLength: 2000, nullable: false),
            IsAiGenerated = table.Column<bool>(nullable: false, defaultValue: true),
            CreatedAt   = table.Column<DateTime>(nullable: false)
        },
        constraints: table =>
        {
            table.PrimaryKey("PK_Flashcards", x => x.Id);
            table.ForeignKey(
                name: "FK_Flashcards_Topics_TopicId",
                column: x => x.TopicId,
                principalTable: "Topics",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        });

    migrationBuilder.CreateIndex("IX_Flashcards_TopicId", "Flashcards", "TopicId");

*/
