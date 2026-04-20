// ─── ServiceRegistration.cs ───────────────────────────────────────────────────
// Файл: src/Infrastructure/ServiceRegistration.cs
// Изменения v5: добавлены IUserFeaturesService, BookmarksViewModel,
//               SpacedRepetitionViewModel, BookmarksContainerViewModel.
//               TopicViewModel-фабрика теперь вызывает SetFeaturesService().

using EduMethodApp.Application.Services;
using EduMethodApp.Application.ViewModels;
using EduMethodApp.Core.Interfaces;
using EduMethodApp.Infrastructure.AI;
using EduMethodApp.Infrastructure.Data;
using EduMethodApp.Infrastructure.Repositories;
using EduMethodApp.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace EduMethodApp.Infrastructure;

/// <summary>Composition root — регистрирует все сервисы в DI-контейнере.</summary>
public static class ServiceRegistration
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        // ── EF Core ────────────────────────────────────────────────────────────
        services.AddDbContextFactory<AppDbContext>(opt =>
            opt.UseSqlite(config.GetConnectionString("Default") ?? "Data Source=edu_method.db"));

        // ── In-memory cache ────────────────────────────────────────────────────
        services.AddMemoryCache();

        // ── Repositories ───────────────────────────────────────────────────────
        services.AddSingleton<IModuleRepository>(sp => new ModuleRepository(
            sp.GetRequiredService<IDbContextFactory<AppDbContext>>(),
            sp.GetRequiredService<ILoggerFactory>(),
            sp.GetRequiredService<IMemoryCache>()));
        services.AddSingleton<ITopicRepository>(sp => new TopicRepository(
            sp.GetRequiredService<IDbContextFactory<AppDbContext>>(),
            sp.GetRequiredService<ILoggerFactory>(),
            sp.GetRequiredService<IMemoryCache>()));
        services.AddSingleton<ITestResultRepository,     TestResultRepository>();
        services.AddSingleton<IAiCacheRepository,        AiCacheRepository>();
        services.AddSingleton<IModuleResourceRepository, ModuleResourceRepository>();
        services.AddSingleton<IConspectusRepository,     ConspectusRepository>();

        // ── Gamification ───────────────────────────────────────────────────────
        services.AddSingleton<IUserXpRepository,      UserXpRepository>();
        services.AddSingleton<IAchievementRepository, AchievementRepository>();
        services.AddSingleton<IXpEventRepository,     XpEventRepository>();
        services.AddSingleton<IGamificationService,   GamificationService>();
        services.AddSingleton<GamificationViewModel>();

        // ── AI ─────────────────────────────────────────────────────────────────
        services.Configure<AiOptions>(config.GetSection(AiOptions.Section));
        services.AddHttpClient<IAiService, AiService>(http =>
        {
            var aiOpts  = config.GetSection(AiOptions.Section).Get<AiOptions>() ?? new AiOptions();
            var baseUrl = aiOpts.BaseUrl.TrimEnd('/') + '/';
            http.BaseAddress = new Uri(baseUrl);
            http.Timeout     = TimeSpan.FromSeconds(60);
        });

        // ── Application Services ───────────────────────────────────────────────
        services.AddSingleton<ITestService,             TestService>();
        services.AddSingleton<ISearchService>(sp => new SearchService(
            sp.GetRequiredService<ITopicRepository>(),
            config.GetConnectionString("Default") ?? "Data Source=edu_method.db"));
        services.AddSingleton<IThemeService,            ThemeService>();
        services.AddSingleton<INavigationService,       NavigationService>();
        services.AddSingleton<IReadingProgressService,  ReadingProgressService>();
        services.AddSingleton<ICurrentUserService,      CurrentUserService>();
        services.AddSingleton<IExportService,           ExportService>();

        // ── NEW: Features (закладки + заметки) ────────────────────────────────
        services.AddSingleton<IUserFeaturesService,     UserFeaturesService>();

        // ── ViewModels ─────────────────────────────────────────────────────────
        services.AddSingleton<MainViewModel>();
        services.AddTransient<HomeViewModel>(sp => new HomeViewModel(
            sp.GetRequiredService<IModuleRepository>(),
            sp.GetRequiredService<ITestService>(),
            sp.GetRequiredService<ICurrentUserService>()));
        services.AddTransient<ModulesViewModel>(sp => new ModulesViewModel(
            sp.GetRequiredService<IModuleRepository>(),
            sp.GetRequiredService<INavigationService>(),
            sp.GetRequiredService<Func<int, TopicViewModel>>(),
            sp.GetRequiredService<IModuleResourceRepository>()));
        services.AddTransient<AiTutorViewModel>();
        services.AddTransient<ConspectusViewModel>();
        services.AddTransient<TestsViewModel>(sp => new TestsViewModel(
            sp.GetRequiredService<ITopicRepository>(),
            sp.GetRequiredService<INavigationService>(),
            sp.GetRequiredService<Func<int, TestViewModel>>()));
        services.AddTransient<HistoryViewModel>(sp => new HistoryViewModel(
            sp.GetRequiredService<ITestService>(),
            sp.GetRequiredService<ITestResultRepository>(),
            sp.GetRequiredService<ICurrentUserService>()));
        services.AddTransient<ProgressViewModel>(sp =>
        {
            var vm = new ProgressViewModel(
                sp.GetRequiredService<IReadingProgressService>(),
                sp.GetRequiredService<ITestResultRepository>(),
                sp.GetRequiredService<IModuleRepository>(),
                sp.GetRequiredService<ICurrentUserService>());
            vm.SetAiService(sp.GetRequiredService<IAiService>());
            vm.SetGamification(sp.GetRequiredService<GamificationViewModel>());
            return vm;
        });

        // ── NEW: Bookmarks + SpacedRepetition ViewModels ───────────────────────
        services.AddTransient<BookmarksViewModel>(sp => new BookmarksViewModel(
            sp.GetRequiredService<IUserFeaturesService>(),
            sp.GetRequiredService<ITopicRepository>(),
            sp.GetRequiredService<ICurrentUserService>(),
            sp.GetRequiredService<INavigationService>(),
            sp.GetRequiredService<Func<int, TopicViewModel>>()));

        services.AddTransient<SpacedRepetitionViewModel>(sp => new SpacedRepetitionViewModel(
            sp.GetRequiredService<IReadingProgressService>(),
            sp.GetRequiredService<ITopicRepository>(),
            sp.GetRequiredService<IModuleRepository>(),
            sp.GetRequiredService<ICurrentUserService>(),
            sp.GetRequiredService<INavigationService>(),
            sp.GetRequiredService<Func<int, TopicViewModel>>()));

        services.AddTransient<BookmarksContainerViewModel>(sp => new BookmarksContainerViewModel(
            sp.GetRequiredService<BookmarksViewModel>(),
            sp.GetRequiredService<SpacedRepetitionViewModel>()));

        // ── NEW: Global search ─────────────────────────────────────────────────
        services.AddTransient<GlobalSearchViewModel>(sp => new GlobalSearchViewModel(
            sp.GetRequiredService<ISearchService>(),
            sp.GetRequiredService<IConspectusRepository>(),
            sp.GetRequiredService<ITopicRepository>()));

        // ── Фабрики для ViewModel с id ─────────────────────────────────────────
        services.AddTransient<Func<int, TopicViewModel>>(sp => topicId =>
        {
            var vm = new TopicViewModel(
                sp.GetRequiredService<ITopicRepository>(),
                sp.GetRequiredService<IAiService>(),
                sp.GetRequiredService<INavigationService>(),
                sp.GetRequiredService<IReadingProgressService>(),
                sp.GetRequiredService<Func<int, TestViewModel>>(),
                topicId);
            vm.SetProgressService(
                sp.GetRequiredService<IReadingProgressService>(),
                sp.GetRequiredService<ICurrentUserService>());
            vm.SetGamification(sp.GetRequiredService<GamificationViewModel>());
            // NEW: инжектируем UserFeaturesService
            vm.SetFeaturesService(sp.GetRequiredService<IUserFeaturesService>());
            // Навигация по соседним темам (Ctrl+→/←)
            vm.TopicVmFactory = sp.GetRequiredService<Func<int, TopicViewModel>>();
            return vm;
        });

        services.AddTransient<Func<int, TestViewModel>>(sp => topicId =>
        {
            var vm = new TestViewModel(
                sp.GetRequiredService<ITestService>(),
                sp.GetRequiredService<ITopicRepository>(),
                sp.GetRequiredService<INavigationService>(),
                sp.GetRequiredService<ICurrentUserService>(),
                topicId);
            vm.SetGamification(sp.GetRequiredService<GamificationViewModel>());
            vm.SetAiService(sp.GetRequiredService<IAiService>());
            return vm;
        });

        return services;
    }
}
