using System.Windows;
using EduMethodApp.Application.ViewModels;
using EduMethodApp.Core.Enums;
using EduMethodApp.Core.Interfaces;
using EduMethodApp.Infrastructure;
using EduMethodApp.Infrastructure.Data;
using EduMethodApp.Presentation.Views;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace EduMethodApp.Presentation;

public partial class App : System.Windows.Application
{
    public static IServiceProvider Services { get; private set; } = null!;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        // ── DI ────────────────────────────────────────────────────────────────
        var config = new ConfigurationBuilder()
            .SetBasePath(AppDomain.CurrentDomain.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true)
            // Локальные секреты — не попадают в репозиторий (см. .gitignore)
            .AddJsonFile("appsettings.local.json", optional: true)
            // Переменная окружения EDUAPP__AI__APIKEY перекроет файл
            .AddEnvironmentVariables(prefix: "EDUAPP__")
            .Build();

        var services = new ServiceCollection();
        services.AddLogging(b => b.AddDebug().SetMinimumLevel(LogLevel.Debug));
        services.AddInfrastructure(config);

        Services = services.BuildServiceProvider();

        // ── БД: получаем контекст через IDbContextFactory ─────────────────────
        // ServiceRegistration регистрирует AddDbContextFactory, а НЕ AddDbContext,
        // поэтому GetRequiredService<AppDbContext>() не работает.
        // Правильный способ — получить контекст через фабрику.
        var dbFactory = Services.GetRequiredService<IDbContextFactory<AppDbContext>>();
        await using (var db = await dbFactory.CreateDbContextAsync())
        {
            // MigrateAsync применяет все ожидающие миграции.
            await db.Database.MigrateAsync();

            // Страховочное создание таблиц геймификации (идемпотентно).
            // Выполняем каждый CREATE отдельно — SQLite не поддерживает
            // несколько операторов в одном ExecuteSqlRawAsync.
            await db.Database.ExecuteSqlRawAsync(
                "CREATE TABLE IF NOT EXISTS AchievementDefinitions (" +
                "Id INTEGER PRIMARY KEY AUTOINCREMENT, " +
                "Key TEXT NOT NULL, Title TEXT NOT NULL, " +
                "Description TEXT NOT NULL, Emoji TEXT NOT NULL, " +
                "XpReward INTEGER NOT NULL DEFAULT 0)");
            await db.Database.ExecuteSqlRawAsync(
                "CREATE UNIQUE INDEX IF NOT EXISTS IX_AchievementDefinitions_Key " +
                "ON AchievementDefinitions(Key)");
            await db.Database.ExecuteSqlRawAsync(
                "CREATE TABLE IF NOT EXISTS UserXp (" +
                "Id INTEGER PRIMARY KEY AUTOINCREMENT, " +
                "UserId INTEGER NOT NULL REFERENCES Users(Id) ON DELETE CASCADE, " +
                "TotalXp INTEGER NOT NULL DEFAULT 0, " +
                "CurrentStreak INTEGER NOT NULL DEFAULT 0, " +
                "MaxStreak INTEGER NOT NULL DEFAULT 0, " +
                "LastActivityDate TEXT)");
            await db.Database.ExecuteSqlRawAsync(
                "CREATE UNIQUE INDEX IF NOT EXISTS IX_UserXp_UserId ON UserXp(UserId)");
            await db.Database.ExecuteSqlRawAsync(
                "CREATE TABLE IF NOT EXISTS UserAchievements (" +
                "Id INTEGER PRIMARY KEY AUTOINCREMENT, " +
                "UserId INTEGER NOT NULL REFERENCES Users(Id) ON DELETE CASCADE, " +
                "AchievementDefinitionId INTEGER NOT NULL " +
                "  REFERENCES AchievementDefinitions(Id) ON DELETE CASCADE, " +
                "UnlockedAt TEXT NOT NULL)");
            await db.Database.ExecuteSqlRawAsync(
                "CREATE UNIQUE INDEX IF NOT EXISTS IX_UserAchievements_Composite " +
                "ON UserAchievements(UserId, AchievementDefinitionId)");
            await db.Database.ExecuteSqlRawAsync(
                "CREATE TABLE IF NOT EXISTS XpEvents (" +
                "Id INTEGER PRIMARY KEY AUTOINCREMENT, " +
                "UserId INTEGER NOT NULL REFERENCES Users(Id) ON DELETE CASCADE, " +
                "Reason TEXT NOT NULL, Context TEXT, " +
                "Delta INTEGER NOT NULL DEFAULT 0, OccurredAt TEXT NOT NULL)");
            await db.Database.ExecuteSqlRawAsync(
                "CREATE INDEX IF NOT EXISTS IX_XpEvents_UserId_OccurredAt " +
                "ON XpEvents(UserId, OccurredAt)");

            // Сид достижений — INSERT OR IGNORE идемпотентен
            var achievements = new (int Id, string Key, string Title, string Desc, string Emoji, int Xp)[]
            {
                (1,  "first_test",  "Первое испытание", "Пройди свой первый тест",        "🎯", 20),
                (2,  "first_topic", "Любопытный ум",    "Открой первую тему",              "📖", 15),
                (3,  "first_ace",   "Отличник",         "Сдай тест на 90% и выше",         "⭐", 40),
                (4,  "tests_5",     "Практикант",       "Пройди 5 тестов",                 "📝", 30),
                (5,  "tests_25",    "Испытанный боец",  "Пройди 25 тестов",                "🛡", 75),
                (6,  "tests_100",   "Ветеран",          "Пройди 100 тестов",               "🎖", 200),
                (7,  "ace_5",       "Перфекционист",    "Сдай 5 тестов на 90%+",           "💎", 60),
                (8,  "ace_10",      "Мастер знаний",    "Сдай 10 тестов на 90%+",          "👑", 100),
                (9,  "topics_10",   "Читатель",         "Прочитай 10 тем",                 "📚", 25),
                (10, "topics_50",   "Библиотекарь",     "Прочитай 50 тем",                 "🗂", 80),
                (11, "streak_3",    "На разогреве",     "3 дня активности подряд",         "🔥", 30),
                (12, "streak_7",    "Упорный",          "7 дней активности подряд",        "💪", 75),
                (13, "streak_30",   "Железная воля",    "30 дней активности подряд",       "🗓", 200),
                (14, "xp_500",      "Первые 500",       "Набери 500 XP",                   "✨", 0),
                (15, "xp_5000",     "Тысячник",         "Набери 5000 XP",                  "🚀", 0),
                (16, "xp_20000",    "Легенда",          "Набери 20 000 XP",                "🌟", 0),
            };
            foreach (var a in achievements)
            {
                await db.Database.ExecuteSqlRawAsync(
                    "INSERT OR IGNORE INTO AchievementDefinitions (Id,Key,Title,Description,Emoji,XpReward) " +
                    "VALUES ({0},{1},{2},{3},{4},{5})",
                    a.Id, a.Key, a.Title, a.Desc, a.Emoji, a.Xp);
            }
        }

        // ── FTS5 ──────────────────────────────────────────────────────────────
        try
        {
            var connStr = config.GetConnectionString("Default") ?? "Data Source=edu_method.db";
            var logger  = Services.GetRequiredService<ILogger<App>>();
            await FtsInitializer.EnsureAsync(connStr, logger);
        }
        catch { /* FTS — оптимизация поиска, не критично */ }

        // ── AI Cache: очистка устаревших записей при старте ───────────────────
        try
        {
            var aiCache = Services.GetRequiredService<IAiCacheRepository>();
            await aiCache.CleanupExpiredAsync();
        }
        catch { /* не критично — приложение продолжает работу */ }

        // ── Тема ──────────────────────────────────────────────────────────────
        var themeService = Services.GetRequiredService<IThemeService>();
        themeService.ThemeChanged += OnThemeChanged;
        OnThemeChanged(null, themeService.CurrentTheme);

        // ── Сплэш ─────────────────────────────────────────────────────────────
        var splash = new SplashWindow();
        splash.ShowDialog();

        if (!splash.StartRequested)
        {
            Shutdown();
            return;
        }

        // ── Онбординг (только при первом запуске) ─────────────────────────────
        var userSettingsPath = System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "EduMethodApp", "user.json");

        if (!System.IO.File.Exists(userSettingsPath))
        {
            var modulesRepo = Services.GetRequiredService<IModuleRepository>();
            var allModules  = await modulesRepo.GetModulesWithSectionsAsync();

            var onboarding = new OnboardingWindow(allModules);
            onboarding.ShowDialog();

            if (!onboarding.Completed)
            {
                Shutdown();
                return;
            }

            // Сохраняем настройки пользователя
            System.IO.Directory.CreateDirectory(
                System.IO.Path.GetDirectoryName(userSettingsPath)!);

            var userSettings = new
            {
                UserName          = onboarding.UserName,
                SelectedModuleIds = onboarding.SelectedModuleIds,
                OnboardingDone    = true
            };
            System.IO.File.WriteAllText(
                userSettingsPath,
                System.Text.Json.JsonSerializer.Serialize(userSettings,
                    new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));

            // Сохраняем Groq API-ключ в appsettings.json если указан
            if (onboarding.GroqApiKey is not null)
            {
                var settingsFile = System.IO.Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory, "appsettings.json");
                if (System.IO.File.Exists(settingsFile))
                {
                    try
                    {
                        var jsonText = System.IO.File.ReadAllText(settingsFile);
                        var node     = System.Text.Json.Nodes.JsonNode.Parse(jsonText)!;
                        if (node["AI"] is System.Text.Json.Nodes.JsonObject aiNode)
                            aiNode["ApiKey"] = onboarding.GroqApiKey;
                        System.IO.File.WriteAllText(settingsFile,
                            node.ToJsonString(new System.Text.Json.JsonSerializerOptions
                                { WriteIndented = true }));
                    }
                    catch { /* не критично — ключ можно ввести позже в настройках */ }
                }
            }
        }

        // ── Главное окно ──────────────────────────────────────────────────────
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        var window = new MainWindow(Services)
        {
            DataContext = Services.GetRequiredService<MainViewModel>()
        };
        MainWindow = window;

        // ── Глобальный перехват необработанных исключений UI-потока ───────────
        // RunSafeAsync обрабатывает ошибки в командах/загрузках через BaseViewModel.ErrorOccurred.
        // DispatcherUnhandledException ловит всё остальное — ошибки в обработчиках событий,
        // привязках данных и прочих местах, где нет try/catch.
        DispatcherUnhandledException += (_, args) =>
        {
            args.Handled = true; // предотвращает крэш приложения
            var msg = args.Exception.Message;
            System.Diagnostics.Debug.WriteLine(
                $"[UnhandledException] {args.Exception.GetType().Name}: {msg}\n{args.Exception.StackTrace}");

            // Показываем toast если главное окно уже видно
            if (window.IsLoaded)
                window.Dispatcher.Invoke(() => window.ShowErrorToast(msg));
        };

        window.Show();
    }

    private void OnThemeChanged(object? sender, AppTheme theme)
    {
        var mergedDicts = Resources.MergedDictionaries;
        var old = mergedDicts.FirstOrDefault(d =>
            d.Source?.OriginalString.Contains("Colors") == true);
        if (old is not null)
            mergedDicts.Remove(old);

        var uri = theme == AppTheme.Dark
            ? new Uri("Themes/ColorsDark.xaml", UriKind.Relative)
            : new Uri("Themes/Colors.xaml",      UriKind.Relative);
        mergedDicts.Insert(0, new ResourceDictionary { Source = uri });
    }
}
