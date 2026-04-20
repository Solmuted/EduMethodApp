using EduMethodApp.Core.Enums;
using EduMethodApp.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace EduMethodApp.Infrastructure.Data;

public partial class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User>             Users       => Set<User>();
    public DbSet<Module>           Modules     => Set<Module>();
    public DbSet<Section>          Sections    => Set<Section>();
    public DbSet<Topic>            Topics      => Set<Topic>();
    public DbSet<Question>         Questions   => Set<Question>();
    public DbSet<Answer>           Answers     => Set<Answer>();
    public DbSet<TestResult>       TestResults => Set<TestResult>();
    public DbSet<UserAnswer>       UserAnswers => Set<UserAnswer>();
    public DbSet<AiCacheEntry>     AiCache     => Set<AiCacheEntry>();
    // Новые таблицы
    public DbSet<ModuleResource>        ModuleResources        => Set<ModuleResource>();
    public DbSet<UserAnswerSelection>   UserAnswerSelections   => Set<UserAnswerSelection>();
    public DbSet<Conspectus>            Conspectuses           => Set<Conspectus>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        base.OnModelCreating(mb);

        mb.Entity<Module>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Title).HasMaxLength(200).IsRequired();
            e.HasMany(x => x.Sections).WithOne(x => x.Module)
             .HasForeignKey(x => x.ModuleId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.Resources).WithOne(x => x.Module)
             .HasForeignKey(x => x.ModuleId).OnDelete(DeleteBehavior.Cascade);
        });

        mb.Entity<ModuleResource>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Label).HasMaxLength(200).IsRequired();
            e.Property(x => x.FilePath).HasMaxLength(1000).IsRequired();
        });

        mb.Entity<Section>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Title).HasMaxLength(200).IsRequired();
            e.HasMany(x => x.Topics).WithOne(x => x.Section)
             .HasForeignKey(x => x.SectionId).OnDelete(DeleteBehavior.Cascade);
        });

        mb.Entity<Topic>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Title).HasMaxLength(300).IsRequired();
            e.Property(x => x.Content).IsRequired();
            e.HasMany(x => x.Questions).WithOne(x => x.Topic)
             .HasForeignKey(x => x.TopicId).OnDelete(DeleteBehavior.Cascade);
        });

        mb.Entity<Question>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Text).HasMaxLength(1000).IsRequired();
            e.HasMany(x => x.Answers).WithOne(x => x.Question)
             .HasForeignKey(x => x.QuestionId).OnDelete(DeleteBehavior.Cascade);
        });

        mb.Entity<UserAnswer>(e =>
        {
            e.HasKey(x => x.Id);
            // SelectedAnswerIds помечен [NotMapped] в модели — EF его игнорирует
            e.HasMany(x => x.Selections).WithOne(x => x.UserAnswer)
             .HasForeignKey(x => x.UserAnswerId).OnDelete(DeleteBehavior.Cascade);
        });

        mb.Entity<UserAnswerSelection>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasOne(x => x.Answer).WithMany()
             .HasForeignKey(x => x.AnswerId).OnDelete(DeleteBehavior.Restrict);
        });

        mb.Entity<TestResult>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasMany(x => x.UserAnswers).WithOne(x => x.TestResult)
             .HasForeignKey(x => x.TestResultId).OnDelete(DeleteBehavior.Cascade);
        });

        mb.Entity<AiCacheEntry>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.PromptHash).IsUnique();
            e.Property(x => x.PromptHash).HasMaxLength(64);
        });

        SeedData(mb);
        ConfigureConspectus(mb);
        ConfigureGamification(mb);
    }

    private static void ConfigureConspectus(ModelBuilder mb)
    {
        mb.Entity<Conspectus>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Title).HasMaxLength(300).IsRequired();
            e.Property(x => x.FilePath).HasMaxLength(1000);
            e.HasOne(x => x.Module).WithMany()
             .HasForeignKey(x => x.ModuleId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Topic).WithMany()
             .HasForeignKey(x => x.TopicId).OnDelete(DeleteBehavior.SetNull)
             .IsRequired(false);
        });

        // ── Seed конспектов ───────────────────────────────────────────────────
        mb.Entity<Conspectus>().HasData(
            // ПМ.01
            new Conspectus { Id=1,  ModuleId=1, TopicId=1,  DownloadCount=47,
                CreatedAt=new DateTime(2025,9,1), IconEmoji="📝",
                Title="Алгоритмизация и структуры данных",
                Description="Понятие алгоритма, блок-схемы, псевдокод. Основные структуры данных: массивы, стек, очередь, список.",
                FilePath="" },
            new Conspectus { Id=2,  ModuleId=1, TopicId=4,  DownloadCount=62,
                CreatedAt=new DateTime(2025,9,5), IconEmoji="🏗️",
                Title="Объектно-ориентированное программирование (ООП)",
                Description="Четыре принципа ООП: инкапсуляция, наследование, полиморфизм, абстракция. Примеры на C#.",
                FilePath="" },
            new Conspectus { Id=3,  ModuleId=1, TopicId=7,  DownloadCount=38,
                CreatedAt=new DateTime(2025,9,12), IconEmoji="⚡",
                Title="Асинхронное программирование в C#",
                Description="Task, async/await, CancellationToken, параллельные задачи. Типичные ошибки и как их избежать.",
                FilePath="" },
            new Conspectus { Id=4,  ModuleId=1, TopicId=8,  DownloadCount=55,
                CreatedAt=new DateTime(2025,9,18), IconEmoji="🔧",
                Title="Принципы SOLID и паттерны проектирования",
                Description="SOLID по примерам. Creational, Structural, Behavioral паттерны: Singleton, Factory, Observer, Strategy.",
                FilePath="" },
            // ПМ.02
            new Conspectus { Id=5,  ModuleId=2, TopicId=10, DownloadCount=71,
                CreatedAt=new DateTime(2025,9,3), IconEmoji="🗄️",
                Title="Реляционные базы данных и нормализация",
                Description="Реляционная модель, первичные и внешние ключи, нормальные формы (1НФ–3НФ), связи между таблицами.",
                FilePath="" },
            new Conspectus { Id=6,  ModuleId=2, TopicId=11, DownloadCount=83,
                CreatedAt=new DateTime(2025,9,8), IconEmoji="📊",
                Title="SQL: DDL и DML — полный справочник",
                Description="CREATE/ALTER/DROP, SELECT с JOIN и подзапросами, агрегатные функции, GROUP BY, HAVING, CTE, оконные функции.",
                FilePath="" },
            new Conspectus { Id=7,  ModuleId=2, TopicId=13, DownloadCount=44,
                CreatedAt=new DateTime(2025,9,20), IconEmoji="🔄",
                Title="Entity Framework Core: Code First",
                Description="DbContext, миграции, CRUD, Include/ThenInclude, AsNoTracking, транзакции, оптимизация запросов.",
                FilePath="" },
            // ПМ.03
            new Conspectus { Id=8,  ModuleId=3, TopicId=14, DownloadCount=29,
                CreatedAt=new DateTime(2025,10,1), IconEmoji="🌐",
                Title="HTML5 и CSS3: семантика и адаптивность",
                Description="Семантические теги, Flexbox, Grid, медиа-запросы, CSS-переменные, анимации.",
                FilePath="" },
            new Conspectus { Id=9,  ModuleId=3, TopicId=15, DownloadCount=51,
                CreatedAt=new DateTime(2025,10,7), IconEmoji="🟨",
                Title="JavaScript: современный синтаксис ES2022+",
                Description="let/const, деструктуризация, spread, Promise, async/await, модули, классы.",
                FilePath="" },
            new Conspectus { Id=10, ModuleId=3, TopicId=16, DownloadCount=36,
                CreatedAt=new DateTime(2025,10,14), IconEmoji="🔌",
                Title="ASP.NET Core Minimal API и REST",
                Description="Routing, middleware, dependency injection, контроллеры, Swagger, CORS, аутентификация JWT.",
                FilePath="" },
            // ПМ.04
            new Conspectus { Id=11, ModuleId=4, TopicId=17, DownloadCount=22,
                CreatedAt=new DateTime(2025,10,5), IconEmoji="🖥️",
                Title="Операционные системы: процессы и память",
                Description="Управление процессами, планировщики, виртуальная память, файловые системы, командная строка.",
                FilePath="" },
            new Conspectus { Id=12, ModuleId=4, TopicId=18, DownloadCount=41,
                CreatedAt=new DateTime(2025,10,11), IconEmoji="🌍",
                Title="Компьютерные сети: модель OSI и TCP/IP",
                Description="Уровни OSI, протоколы TCP/UDP/IP, DNS, HTTP/HTTPS, порты, маршрутизация.",
                FilePath="" },
            // ПМ.05
            new Conspectus { Id=13, ModuleId=5, TopicId=19, DownloadCount=67,
                CreatedAt=new DateTime(2025,10,3), IconEmoji="🌿",
                Title="Git: контроль версий от основ до Git Flow",
                Description="Базовые команды, ветки, merge/rebase, стратегии ветвления, .gitignore, работа с remote.",
                FilePath="" },
            new Conspectus { Id=14, ModuleId=5, TopicId=20, DownloadCount=33,
                CreatedAt=new DateTime(2025,10,9), IconEmoji="🧪",
                Title="Тестирование ПО: xUnit, Moq, AAA",
                Description="Пирамида тестирования, unit/integration/e2e тесты, xUnit, Moq, FluentAssertions.",
                FilePath="" },
            new Conspectus { Id=15, ModuleId=5, TopicId=21, DownloadCount=58,
                CreatedAt=new DateTime(2025,10,16), IconEmoji="🐳",
                Title="Docker и CI/CD: контейнеризация проекта",
                Description="Dockerfile, docker-compose, volumes, networks, GitHub Actions / GitLab CI пайплайны.",
                FilePath="" }
        );
    }

    private static void SeedData(ModelBuilder mb)
    {
        mb.Entity<User>().HasData(
            new User { Id = 1, Name = "Студент", Email = "student@edu.local" }
        );

        // ── Modules ───────────────────────────────────────────────────────────
        mb.Entity<Module>().HasData(
            new Module { Id = 1, Title = "ПМ.01 Разработка программных модулей",       Description = "Алгоритмизация, ООП, C#, паттерны проектирования.",              IconPath = "code",     OrderIndex = 1 },
            new Module { Id = 2, Title = "ПМ.02 Базы данных и SQL",                    Description = "Реляционные БД, SQL, ORM и Entity Framework Core.",               IconPath = "database", OrderIndex = 2 },
            new Module { Id = 3, Title = "ПМ.03 Web-разработка",                       Description = "HTML, CSS, JavaScript, ASP.NET Core, REST API.",                  IconPath = "web",      OrderIndex = 3 },
            new Module { Id = 4, Title = "ПМ.04 Операционные системы и сети",          Description = "Архитектура ОС, командная строка, сетевые протоколы.",             IconPath = "server",   OrderIndex = 4 },
            new Module { Id = 5, Title = "ПМ.05 Инструменты разработки",               Description = "Git, тестирование, CI/CD, Docker, принципы SOLID.",               IconPath = "tools",    OrderIndex = 5 }
        );

        // ── Sections ──────────────────────────────────────────────────────────
        mb.Entity<Section>().HasData(
            new Section { Id = 1,  ModuleId = 1, Title = "Основы алгоритмизации",                      OrderIndex = 1 },
            new Section { Id = 2,  ModuleId = 1, Title = "Объектно-ориентированное программирование",   OrderIndex = 2 },
            new Section { Id = 3,  ModuleId = 1, Title = "Язык C# и .NET",                             OrderIndex = 3 },
            new Section { Id = 4,  ModuleId = 1, Title = "Паттерны проектирования",                    OrderIndex = 4 },
            new Section { Id = 5,  ModuleId = 2, Title = "Реляционные базы данных",                    OrderIndex = 1 },
            new Section { Id = 6,  ModuleId = 2, Title = "Язык SQL",                                   OrderIndex = 2 },
            new Section { Id = 7,  ModuleId = 2, Title = "ORM и Entity Framework Core",                OrderIndex = 3 },
            new Section { Id = 8,  ModuleId = 3, Title = "Основы HTML и CSS",                         OrderIndex = 1 },
            new Section { Id = 9,  ModuleId = 3, Title = "JavaScript",                                 OrderIndex = 2 },
            new Section { Id = 10, ModuleId = 3, Title = "ASP.NET Core и REST",                        OrderIndex = 3 },
            new Section { Id = 11, ModuleId = 4, Title = "Операционные системы",                       OrderIndex = 1 },
            new Section { Id = 12, ModuleId = 4, Title = "Компьютерные сети",                          OrderIndex = 2 },
            new Section { Id = 13, ModuleId = 5, Title = "Git и контроль версий",                      OrderIndex = 1 },
            new Section { Id = 14, ModuleId = 5, Title = "Тестирование ПО",                            OrderIndex = 2 },
            new Section { Id = 15, ModuleId = 5, Title = "Docker и CI/CD",                             OrderIndex = 3 }
        );

        // ── Topics ────────────────────────────────────────────────────────────
        mb.Entity<Topic>().HasData(

            new Topic { Id = 1, SectionId = 1, OrderIndex = 1, EstimatedMinutes = 15, ContentFormat = ContentFormat.Markdown,
                Title = "Понятие алгоритма и его свойства",
                Content = "## Понятие алгоритма\n\n**Алгоритм** — конечная последовательность чётко определённых инструкций, ведущая к решению задачи за конечное число шагов.\n\n### Свойства алгоритма\n\n| Свойство | Описание |\n|----------|----------|\n| **Дискретность** | Алгоритм разбит на отдельные шаги |\n| **Определённость** | Каждый шаг однозначно определён |\n| **Конечность** | Завершается за конечное число шагов |\n| **Результативность** | Всегда даёт результат |\n| **Массовость** | Применим для класса однотипных задач |\n\n### Способы записи\n\n1. **Словесный** — описание на естественном языке\n2. **Псевдокод** — формализованный текст\n3. **Блок-схема** — графическое представление (ГОСТ 19.701)\n4. **Язык программирования** — исполняемая запись\n\n```csharp\n// Нахождение максимума двух чисел\nint Max(int a, int b) => a > b ? a : b;\nConsole.WriteLine(Max(7, 3)); // 7\n```" },

            new Topic { Id = 2, SectionId = 1, OrderIndex = 2, EstimatedMinutes = 20, ContentFormat = ContentFormat.Markdown,
                Title = "Типы данных и переменные в C#",
                Content = "## Типы данных в C#\n\nC# — строго типизированный язык. Каждая переменная имеет тип, известный на этапе компиляции.\n\n### Примитивные (значимые) типы\n\n| Тип | Псевдоним | Размер | Диапазон |\n|-----|-----------|--------|----------|\n| `System.Int32` | `int` | 4 байта | −2 147 483 648 … 2 147 483 647 |\n| `System.Int64` | `long` | 8 байт | ±9.2 × 10¹⁸ |\n| `System.Double` | `double` | 8 байт | ±1.7 × 10³⁰⁸ |\n| `System.Decimal` | `decimal` | 16 байт | 28–29 значащих цифр |\n| `System.Boolean` | `bool` | 1 байт | `true` / `false` |\n| `System.Char` | `char` | 2 байта | Unicode-символ |\n\n### Объявление переменных\n\n```csharp\nint age = 20;\nvar salary = 55_000.50m;  // decimal, вывод типа\nconst double PI = 3.14159;\n\n// Nullable\nint? nullableInt = null;\nstring? nullableStr = null;\n```\n\n### Преобразование типов\n\n```csharp\ndouble d = 3.99;\nint i = (int)d;     // i == 3 (усечение)\n\nbool ok = int.TryParse(\"abc\", out int result); // ok == false\n```" },

            new Topic { Id = 3, SectionId = 1, OrderIndex = 3, EstimatedMinutes = 25, ContentFormat = ContentFormat.Markdown,
                Title = "Массивы и коллекции",
                Content = "## Массивы и коллекции в C#\n\n### Массивы\n\n```csharp\nint[] primes = { 2, 3, 5, 7, 11 };\nforeach (var p in primes) Console.WriteLine(p);\n\nint[,] matrix = new int[3, 3]; // Двумерный\n```\n\n### Обобщённые коллекции (System.Collections.Generic)\n\n| Коллекция | Особенность |\n|-----------|-------------|\n| `List<T>` | Динамический массив |\n| `Dictionary<K,V>` | Хэш-таблица ключ → значение |\n| `HashSet<T>` | Множество уникальных элементов |\n| `Queue<T>` | Очередь FIFO |\n| `Stack<T>` | Стек LIFO |\n\n```csharp\nvar list = new List<string> { \"C#\", \"Python\", \"Go\" };\nlist.Add(\"Rust\");\nConsole.WriteLine(list.Count); // 4\n```\n\n### LINQ\n\n```csharp\nint[] numbers = { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 };\n\nvar evenSquares = numbers\n    .Where(n => n % 2 == 0)\n    .Select(n => n * n)\n    .ToList(); // { 4, 16, 36, 64, 100 }\n\nint sum = numbers.Where(n => n > 5).Sum(); // 40\n```" },

            new Topic { Id = 4, SectionId = 2, OrderIndex = 1, EstimatedMinutes = 30, ContentFormat = ContentFormat.Markdown,
                Title = "Классы, объекты и инкапсуляция",
                Content = "## Классы и объекты\n\n```csharp\npublic class BankAccount\n{\n    private decimal _balance;\n    public string Owner { get; }\n\n    public BankAccount(string owner, decimal initialBalance)\n    {\n        Owner = owner;\n        _balance = initialBalance;\n    }\n\n    public void Deposit(decimal amount)\n    {\n        if (amount <= 0) throw new ArgumentException(\"Сумма должна быть положительной\");\n        _balance += amount;\n    }\n\n    public bool Withdraw(decimal amount)\n    {\n        if (amount > _balance) return false;\n        _balance -= amount;\n        return true;\n    }\n\n    public decimal GetBalance() => _balance;\n}\n```\n\n### Модификаторы доступа\n\n| Модификатор | Доступ |\n|-------------|--------|\n| `public` | Везде |\n| `private` | Только внутри класса |\n| `protected` | В классе и наследниках |\n| `internal` | Внутри сборки |\n\n### Свойства (Properties)\n\n```csharp\npublic class Person\n{\n    private int _age;\n    public int Age\n    {\n        get => _age;\n        set => _age = value >= 0 ? value : throw new ArgumentOutOfRangeException();\n    }\n    public string Name { get; set; } = string.Empty;\n    public DateTime BirthDate { get; init; }\n}\n```" },

            new Topic { Id = 5, SectionId = 2, OrderIndex = 2, EstimatedMinutes = 30, ContentFormat = ContentFormat.Markdown,
                Title = "Наследование и полиморфизм",
                Content = "## Наследование\n\n```csharp\npublic abstract class Shape\n{\n    public string Color { get; set; } = \"Black\";\n    public abstract double Area();\n    public virtual string Describe() =>\n        $\"{GetType().Name}: площадь = {Area():F2}, цвет = {Color}\";\n}\n\npublic class Circle : Shape\n{\n    public double Radius { get; }\n    public Circle(double r) => Radius = r;\n    public override double Area() => Math.PI * Radius * Radius;\n}\n\npublic class Rectangle : Shape\n{\n    public double Width { get; }\n    public double Height { get; }\n    public Rectangle(double w, double h) { Width = w; Height = h; }\n    public override double Area() => Width * Height;\n}\n```\n\n### Полиморфизм\n\n```csharp\nList<Shape> shapes = new() { new Circle(5), new Rectangle(4, 6) };\nforeach (var s in shapes)\n    Console.WriteLine(s.Describe());\n```\n\n### Интерфейсы\n\n```csharp\npublic interface IDrawable { void Draw(); }\npublic interface ISaveable { void SaveToFile(string path); }\n\npublic class Diagram : IDrawable, ISaveable\n{\n    public void Draw() => Console.WriteLine(\"Рисую...\");\n    public void SaveToFile(string path) => File.WriteAllText(path, \"data\");\n}\n```" },

            new Topic { Id = 6, SectionId = 3, OrderIndex = 1, EstimatedMinutes = 25, ContentFormat = ContentFormat.Markdown,
                Title = "Обработка исключений",
                Content = "## Обработка исключений в C#\n\n```csharp\ntry\n{\n    int[] arr = new int[3];\n    arr[10] = 42; // IndexOutOfRangeException\n}\ncatch (IndexOutOfRangeException ex)\n{\n    Console.WriteLine($\"Выход за пределы: {ex.Message}\");\n}\ncatch (Exception ex) when (ex is not OperationCanceledException)\n{\n    Console.WriteLine($\"Общая ошибка: {ex.Message}\");\n}\nfinally\n{\n    Console.WriteLine(\"Выполняется всегда\");\n}\n```\n\n### Собственные исключения\n\n```csharp\npublic class InsufficientFundsException : Exception\n{\n    public decimal Amount { get; }\n    public InsufficientFundsException(decimal amount)\n        : base($\"Недостаточно средств: требуется {amount:C}\")\n    {\n        Amount = amount;\n    }\n}\n```\n\n### Паттерн Result\n\n```csharp\npublic record Result<T>(bool IsSuccess, T? Value, string? Error)\n{\n    public static Result<T> Ok(T value) => new(true, value, null);\n    public static Result<T> Fail(string error) => new(false, default, error);\n}\n```" },

            new Topic { Id = 7, SectionId = 3, OrderIndex = 2, EstimatedMinutes = 35, ContentFormat = ContentFormat.Markdown,
                Title = "Асинхронное программирование async/await",
                Content = "## Асинхронное программирование\n\n`async/await` позволяет писать неблокирующий код в синхронном стиле.\n\n```csharp\npublic async Task<string> FetchDataAsync(string url)\n{\n    using var client = new HttpClient();\n    return await client.GetStringAsync(url);\n}\n```\n\n### Параллельные задачи\n\n```csharp\nvar t1 = FetchDataAsync(\"https://api.example.com/users\");\nvar t2 = FetchDataAsync(\"https://api.example.com/orders\");\nstring[] results = await Task.WhenAll(t1, t2);\n```\n\n### CancellationToken\n\n```csharp\npublic async Task ProcessAsync(CancellationToken ct)\n{\n    for (int i = 0; i < 100; i++)\n    {\n        ct.ThrowIfCancellationRequested();\n        await Task.Delay(100, ct);\n    }\n}\n\nusing var cts = new CancellationTokenSource(TimeSpan.FromSeconds(3));\ntry { await ProcessAsync(cts.Token); }\ncatch (OperationCanceledException) { Console.WriteLine(\"Отменено\"); }\n```\n\n### Типичные ошибки\n\n```csharp\n// Плохо: блокирует поток, может вызвать deadlock\nvar result = FetchDataAsync(url).Result;\n\n// Хорошо\nvar result = await FetchDataAsync(url);\n\n// Плохо: нельзя поймать исключение\nasync void BadMethod() { ... }\n\n// Хорошо\nasync Task GoodMethod() { ... }\n```" },

            new Topic { Id = 8, SectionId = 4, OrderIndex = 1, EstimatedMinutes = 30, ContentFormat = ContentFormat.Markdown,
                Title = "Принципы SOLID",
                Content = "## Принципы SOLID\n\n### S — Single Responsibility\nКласс должен иметь **одну причину для изменения**.\n\n```csharp\n// Разделяем: данные, репозиторий, отчёт\npublic class Employee { public string Name { get; set; } = \"\"; }\npublic class EmployeeRepository { public void Save(Employee e) { /* ... */ } }\npublic class EmployeeReporter { public string Report(Employee e) => $\"Сотрудник: {e.Name}\"; }\n```\n\n### O — Open/Closed\nОткрыт для **расширения**, закрыт для **изменения**.\n\n```csharp\npublic abstract class Discount { public abstract decimal Apply(decimal price); }\npublic class TenPercent   : Discount { public override decimal Apply(decimal p) => p * 0.9m; }\npublic class SeasonalSale : Discount { public override decimal Apply(decimal p) => p * 0.75m; }\n```\n\n### D — Dependency Inversion\nЗависеть от **абстракций**, а не от конкретных реализаций.\n\n```csharp\n// Плохо\npublic class OrderService { private SqlOrderRepository _repo = new(); }\n\n// Хорошо\npublic class OrderService\n{\n    private readonly IOrderRepository _repo;\n    public OrderService(IOrderRepository repo) => _repo = repo;\n}\n```" },

            new Topic { Id = 9, SectionId = 4, OrderIndex = 2, EstimatedMinutes = 35, ContentFormat = ContentFormat.Markdown,
                Title = "Паттерны проектирования: Creational",
                Content = "## Порождающие паттерны\n\n### Singleton\n\n```csharp\npublic sealed class AppSettings\n{\n    private static readonly Lazy<AppSettings> _instance =\n        new(() => new AppSettings());\n    public static AppSettings Instance => _instance.Value;\n    private AppSettings() { }\n    public string ConnectionString { get; set; } = \"Server=localhost\";\n}\n```\n\n### Factory Method\n\n```csharp\npublic static Logger Create(string type) => type switch\n{\n    \"file\"    => new FileLogger(),\n    \"console\" => new ConsoleLogger(),\n    \"db\"      => new DatabaseLogger(),\n    _          => throw new ArgumentException($\"Неизвестный тип: {type}\")\n};\n```\n\n### Builder (Fluent API)\n\n```csharp\nvar sql = new QueryBuilder()\n    .From(\"Users\")\n    .Where(\"Age >= 18\")\n    .Where(\"IsActive = 1\")\n    .Limit(50)\n    .Build();\n// SELECT * FROM Users WHERE Age >= 18 AND IsActive = 1 LIMIT 50\n```" },

            new Topic { Id = 10, SectionId = 5, OrderIndex = 1, EstimatedMinutes = 25, ContentFormat = ContentFormat.Markdown,
                Title = "Реляционная модель данных",
                Content = "## Реляционная модель\n\n| Термин | Описание |\n|--------|----------|\n| **Таблица** | Двумерная структура: строки × столбцы |\n| **Первичный ключ (PK)** | Уникальный идентификатор строки |\n| **Внешний ключ (FK)** | Ссылка на PK другой таблицы |\n\n### Нормальные формы\n\n**1НФ** — все атрибуты атомарны.\n**2НФ** — 1НФ + все не-ключевые атрибуты зависят от *всего* PK.\n**3НФ** — 2НФ + нет транзитивных зависимостей.\n\n### Типы связей\n\n```\nОдин-ко-многим (1:N)   Студент ──< Оценки\nМногие-ко-многим (M:N) Студенты >─< Курсы (через таблицу-связку)\nОдин-к-одному (1:1)    Пользователь ── Профиль\n```" },

            new Topic { Id = 11, SectionId = 6, OrderIndex = 1, EstimatedMinutes = 35, ContentFormat = ContentFormat.Markdown,
                Title = "DDL: создание и изменение таблиц",
                Content = "## DDL — Data Definition Language\n\n### CREATE TABLE\n\n```sql\nCREATE TABLE Students (\n    Id        INT           PRIMARY KEY IDENTITY(1,1),\n    Name      NVARCHAR(100) NOT NULL,\n    BirthDate DATE,\n    Email     NVARCHAR(200) UNIQUE,\n    GroupId   INT           NOT NULL REFERENCES Groups(Id) ON DELETE CASCADE,\n    GPA       DECIMAL(3,2)  DEFAULT 0.00\n);\n```\n\n### ALTER TABLE\n\n```sql\nALTER TABLE Students ADD Phone NVARCHAR(20);\nALTER TABLE Students ALTER COLUMN Name NVARCHAR(200) NOT NULL;\nALTER TABLE Students DROP COLUMN Phone;\nALTER TABLE Students ADD CONSTRAINT chk_gpa CHECK (GPA BETWEEN 0 AND 5);\n```\n\n### Индексы\n\n```sql\nCREATE INDEX idx_students_email ON Students(Email);\nCREATE UNIQUE INDEX idx_enrollment ON Enrollments(StudentId, CourseId);\n```\n\n### DROP и TRUNCATE\n\n```sql\nDROP TABLE Students;     -- Удалить таблицу со структурой\nTRUNCATE TABLE AuditLog; -- Очистить данные, сохранив структуру\n```" },

            new Topic { Id = 12, SectionId = 6, OrderIndex = 2, EstimatedMinutes = 40, ContentFormat = ContentFormat.Markdown,
                Title = "DML: SELECT, JOIN и агрегаты",
                Content = "## DML — Data Manipulation Language\n\n### SELECT с JOIN\n\n```sql\nSELECT s.Name, s.GPA, g.Title AS GroupName\nFROM Students s\nJOIN Groups g ON s.GroupId = g.Id\nWHERE s.GPA >= 4.0\nORDER BY s.GPA DESC;\n```\n\n### Типы JOIN\n\n```sql\n-- INNER JOIN — только совпадающие записи\nSELECT s.Name, COUNT(e.Id) AS CoursesCount\nFROM Students s\nINNER JOIN Enrollments e ON s.Id = e.StudentId\nGROUP BY s.Name;\n\n-- LEFT JOIN — все студенты, даже без курсов\nSELECT s.Name, COUNT(e.Id) AS CoursesCount\nFROM Students s\nLEFT JOIN Enrollments e ON s.Id = e.StudentId\nGROUP BY s.Name;\n```\n\n### Агрегаты и GROUP BY\n\n```sql\nSELECT g.Title, COUNT(s.Id) AS Students, AVG(s.GPA) AS AvgGPA\nFROM Groups g\nLEFT JOIN Students s ON s.GroupId = g.Id\nGROUP BY g.Title\nHAVING COUNT(s.Id) > 5\nORDER BY AvgGPA DESC;\n```\n\n### CTE\n\n```sql\nWITH TopStudents AS (\n    SELECT Id, Name, GPA,\n           RANK() OVER (PARTITION BY GroupId ORDER BY GPA DESC) AS Rnk\n    FROM Students\n)\nSELECT * FROM TopStudents WHERE Rnk <= 3;\n```" },

            new Topic { Id = 13, SectionId = 7, OrderIndex = 1, EstimatedMinutes = 30, ContentFormat = ContentFormat.Markdown,
                Title = "Entity Framework Core — основы",
                Content = "## Entity Framework Core\n\nEF Core — ORM для .NET: работа с БД через объекты C#.\n\n### Установка\n\n```bash\ndotnet add package Microsoft.EntityFrameworkCore.SqlServer\ndotnet add package Microsoft.EntityFrameworkCore.Tools\n```\n\n### Модели и DbContext\n\n```csharp\npublic class AppDbContext : DbContext\n{\n    public DbSet<Student> Students => Set<Student>();\n\n    protected override void OnConfiguring(DbContextOptionsBuilder o) =>\n        o.UseSqlServer(\"Server=.;Database=AppDb;Trusted_Connection=True\");\n}\n```\n\n### Миграции\n\n```bash\ndotnet ef migrations add InitialCreate\ndotnet ef database update\ndotnet ef migrations remove\n```\n\n### CRUD\n\n```csharp\n// Create\ndb.Students.Add(new Student { Name = \"Анна\", GroupId = 1 });\nawait db.SaveChangesAsync();\n\n// Read с Include и AsNoTracking\nvar students = await db.Students\n    .Include(s => s.Group)\n    .Where(s => s.Group.Title == \"ИС-21\")\n    .AsNoTracking()\n    .ToListAsync();\n\n// Update\nvar s = await db.Students.FindAsync(1);\nif (s is not null) { s.Name = \"Новое имя\"; await db.SaveChangesAsync(); }\n\n// Delete\nvar del = await db.Students.FindAsync(5);\nif (del is not null) { db.Students.Remove(del); await db.SaveChangesAsync(); }\n```" },

            new Topic { Id = 14, SectionId = 8, OrderIndex = 1, EstimatedMinutes = 25, ContentFormat = ContentFormat.Markdown,
                Title = "HTML5: структура и семантика",
                Content = "## HTML5 — HyperText Markup Language\n\n### Базовый шаблон\n\n```html\n<!DOCTYPE html>\n<html lang=\"ru\">\n<head>\n    <meta charset=\"UTF-8\">\n    <meta name=\"viewport\" content=\"width=device-width, initial-scale=1.0\">\n    <title>Моя страница</title>\n</head>\n<body>\n    <header><nav><a href=\"/\">Главная</a></nav></header>\n    <main>\n        <article>\n            <h1>Заголовок</h1>\n            <p>Текст статьи.</p>\n        </article>\n    </main>\n    <footer>© 2025</footer>\n</body>\n</html>\n```\n\n### Семантические теги HTML5\n\n| Тег | Назначение |\n|-----|----------|\n| `<header>` | Шапка |\n| `<nav>` | Навигация |\n| `<main>` | Основное содержимое |\n| `<article>` | Самостоятельный контент |\n| `<aside>` | Боковая панель |\n| `<footer>` | Подвал |" },

            new Topic { Id = 15, SectionId = 9, OrderIndex = 1, EstimatedMinutes = 35, ContentFormat = ContentFormat.Markdown,
                Title = "JavaScript: основы языка",
                Content = "## JavaScript\n\n### Переменные и типы\n\n```javascript\nlet name = 'Иван';\nconst PI = 3.14159;\nconsole.log(typeof name); // 'string'\n```\n\n### Функции\n\n```javascript\nconst add = (a, b) => a + b;\nconst power = (base, exp = 2) => Math.pow(base, exp);\nconsole.log(power(3));     // 9\nconsole.log(power(2, 10)); // 1024\n```\n\n### Массивы и деструктуризация\n\n```javascript\nconst [first, ...rest] = [1, 2, 3, 4, 5];\nconst nums = [1, 2, 3];\nconst more = [...nums, 4, 5]; // [1, 2, 3, 4, 5]\n```\n\n### async/await\n\n```javascript\nasync function loadProfile(id) {\n    try {\n        const res = await fetch(`/api/users/${id}`);\n        const user = await res.json();\n        console.log(user.name);\n    } catch (e) {\n        console.error('Ошибка:', e.message);\n    }\n}\n```" },

            new Topic { Id = 16, SectionId = 10, OrderIndex = 1, EstimatedMinutes = 40, ContentFormat = ContentFormat.Markdown,
                Title = "ASP.NET Core — REST API",
                Content = "## ASP.NET Core REST API\n\n```csharp\nvar builder = WebApplication.CreateBuilder(args);\nbuilder.Services.AddEndpointsApiExplorer();\nbuilder.Services.AddSwaggerGen();\nvar app = builder.Build();\napp.UseSwagger(); app.UseSwaggerUI();\n\napp.MapGet(\"/api/students\", async (AppDbContext db) =>\n    await db.Students.AsNoTracking().ToListAsync());\n\napp.MapGet(\"/api/students/{id}\", async (int id, AppDbContext db) =>\n    await db.Students.FindAsync(id) is Student s\n        ? Results.Ok(s)\n        : Results.NotFound());\n\napp.MapPost(\"/api/students\", async (Student student, AppDbContext db) =>\n{\n    db.Students.Add(student);\n    await db.SaveChangesAsync();\n    return Results.Created($\"/api/students/{student.Id}\", student);\n});\napp.Run();\n```\n\n### HTTP статус-коды\n\n| Код | Значение |\n|-----|----------|\n| 200 OK | Успех |\n| 201 Created | Ресурс создан |\n| 204 No Content | Успех без тела |\n| 404 Not Found | Не найдено |\n| 500 Internal Server Error | Ошибка сервера |" },

            new Topic { Id = 17, SectionId = 11, OrderIndex = 1, EstimatedMinutes = 25, ContentFormat = ContentFormat.Markdown,
                Title = "Основы операционных систем",
                Content = "## Операционные системы\n\nОС управляет аппаратными ресурсами и предоставляет сервисы приложениям.\n\n### Основные функции\n\n- **Управление процессами** — создание, планирование\n- **Управление памятью** — виртуальная память\n- **Файловые системы** — NTFS, ext4, FAT32\n- **Безопасность** — пользователи и права\n\n### PowerShell\n\n```powershell\ncd C:\\Projects\nls                          # Список файлов\nmkdir NewFolder\nGet-Process                 # Список процессов\nipconfig                    # IP-адреса\n```\n\n### Linux Bash\n\n```bash\npwd && ls -la\nchmod 755 script.sh        # rwxr-xr-x\nps aux                     # Все процессы\ntop                        # Монитор ресурсов\nkill -9 PID\n```" },

            new Topic { Id = 18, SectionId = 12, OrderIndex = 1, EstimatedMinutes = 30, ContentFormat = ContentFormat.Markdown,
                Title = "Модель OSI и стек TCP/IP",
                Content = "## Компьютерные сети\n\n### Модель OSI\n\n| Уровень | Название | Протоколы |\n|---------|----------|-----------|\n| 7 | Прикладной | HTTP, HTTPS, FTP, DNS |\n| 4 | Транспортный | TCP, UDP |\n| 3 | Сетевой | IP, ICMP |\n| 2 | Канальный | Ethernet, Wi-Fi |\n| 1 | Физический | Кабели, оптоволокно |\n\n### TCP vs UDP\n\n| | TCP | UDP |\n|--|-----|-----|\n| Надёжность | Гарантированная | Без гарантий |\n| Применение | HTTP, FTP | DNS, видео |\n\n### Основные порты\n\n| Порт | Сервис |\n|------|--------|\n| 22 | SSH |\n| 80 | HTTP |\n| 443 | HTTPS |\n| 3306 | MySQL |\n| 5432 | PostgreSQL |\n| 1433 | SQL Server |" },

            new Topic { Id = 19, SectionId = 13, OrderIndex = 1, EstimatedMinutes = 30, ContentFormat = ContentFormat.Markdown,
                Title = "Git: система контроля версий",
                Content = "## Git — Distributed Version Control System\n\n### Базовые команды\n\n```bash\ngit init\ngit clone https://github.com/...\ngit status && git diff\ngit add . && git commit -m \"feat: add login\"\n\n# Ветки\ngit branch feature/login\ngit checkout -b hotfix/bug-42\ngit merge feature/login\n\n# Удалённый репозиторий\ngit push origin main\ngit pull origin main\n```\n\n### Git Flow\n\n```\nmain    ●────────────────────────● (релиз)\n         \\\n develop  ●───●───●───────●───●\n                   \\     /\nfeature             ●───●\n```\n\n### .gitignore для .NET\n\n```gitignore\nbin/\nobj/\n*.user\n.vs/\nappsettings.Development.json\n.env\n```" },

            new Topic { Id = 20, SectionId = 14, OrderIndex = 1, EstimatedMinutes = 35, ContentFormat = ContentFormat.Markdown,
                Title = "Тестирование ПО: unit-тесты на xUnit",
                Content = "## Тестирование ПО\n\n### Пирамида тестирования\n\n```\n      /\\ E2E — медленные\n     /──\\\n    / Intg\\\n   /──────\\\n  / Unit   \\ — быстрые, дешёвые\n /──────────\\\n```\n\n### xUnit\n\n```csharp\npublic class BankAccountTests\n{\n    [Fact]\n    public void Deposit_Positive_IncreasesBalance()\n    {\n        var acc = new BankAccount(\"Test\", 100m);\n        acc.Deposit(50m);\n        Assert.Equal(150m, acc.GetBalance());\n    }\n\n    [Theory]\n    [InlineData(0)]\n    [InlineData(-100)]\n    public void Deposit_NonPositive_Throws(decimal amount)\n    {\n        var acc = new BankAccount(\"Test\", 100m);\n        Assert.Throws<ArgumentException>(() => acc.Deposit(amount));\n    }\n}\n```\n\n### Moq\n\n```csharp\nvar mockRepo = new Mock<IOrderRepository>();\nmockRepo.Setup(r => r.SaveAsync(It.IsAny<Order>())).ReturnsAsync(42);\nvar service = new OrderService(mockRepo.Object);\nint id = await service.PlaceOrderAsync(new Order { Amount = 100 });\nAssert.Equal(42, id);\nmockRepo.Verify(r => r.SaveAsync(It.IsAny<Order>()), Times.Once);\n```" },

            new Topic { Id = 21, SectionId = 15, OrderIndex = 1, EstimatedMinutes = 35, ContentFormat = ContentFormat.Markdown,
                Title = "Docker: контейнеризация приложений",
                Content = "## Docker\n\n### Dockerfile для .NET\n\n```dockerfile\nFROM mcr.microsoft.com/dotnet/sdk:8.0 AS build\nWORKDIR /src\nCOPY *.csproj .\nRUN dotnet restore\nCOPY . .\nRUN dotnet publish -c Release -o /app/publish\n\nFROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime\nWORKDIR /app\nCOPY --from=build /app/publish .\nEXPOSE 8080\nENTRYPOINT [\"dotnet\", \"MyApp.dll\"]\n```\n\n### Основные команды\n\n```bash\ndocker build -t myapp:1.0 .\ndocker run -p 8080:8080 myapp:1.0\ndocker ps && docker logs <id>\ndocker stop <id> && docker rm <id>\n```\n\n### Docker Compose\n\n```yaml\nservices:\n  api:\n    build: .\n    ports: [\"8080:8080\"]\n    depends_on: [db]\n  db:\n    image: mcr.microsoft.com/mssql/server:2022-latest\n    environment:\n      SA_PASSWORD: \"StrongP@ssw0rd\"\n      ACCEPT_EULA: \"Y\"\n```\n\n```bash\ndocker compose up -d\ndocker compose down\n```" }
        );

        // ── Questions ─────────────────────────────────────────────────────────
        // Модуль 1 (ПМ.01): Topics 1-9 — 10 вопросов (Id 1-10)
        // Модуль 2 (ПМ.02): Topics 10-13 — 10 вопросов (Id 11-20)
        // Модуль 3 (ПМ.03): Topics 14-16 — 10 вопросов (Id 21-30)
        // Модуль 4 (ПМ.04): Topics 17-18 — 10 вопросов (Id 31-40)
        // Модуль 5 (ПМ.05): Topics 19-21 — 10 вопросов (Id 41-50)
        mb.Entity<Question>().HasData(
            // ── ПМ.01 Разработка программных модулей ──────────────────────────
            new Question { Id = 1,  TopicId = 1,  Type = QuestionType.SingleChoice,   Points = 1, Text = "Какое свойство алгоритма означает, что он разбит на отдельные шаги?",                 Explanation = "Дискретность — алгоритм состоит из отдельных чётко разграниченных шагов." },
            new Question { Id = 2,  TopicId = 1,  Type = QuestionType.SingleChoice,   Points = 1, Text = "Свойство алгоритма, гарантирующее его завершение за конечное число шагов:",           Explanation = "Конечность — алгоритм обязательно должен завершиться." },
            new Question { Id = 3,  TopicId = 2,  Type = QuestionType.SingleChoice,   Points = 1, Text = "Какой тип данных в C# занимает 8 байт и хранит большие целые числа?",                 Explanation = "long (System.Int64) занимает 8 байт и хранит значения до ±9.2×10¹⁸." },
            new Question { Id = 4,  TopicId = 2,  Type = QuestionType.MultipleChoice, Points = 2, Text = "Какие из следующих типов являются значимыми (value types) в C#?",                     Explanation = "int, bool, double и char — значимые типы, хранящиеся в стеке." },
            new Question { Id = 5,  TopicId = 3,  Type = QuestionType.SingleChoice,   Points = 1, Text = "Какая коллекция в C# гарантирует уникальность элементов и даёт O(1) для Contains?",  Explanation = "HashSet<T> хранит только уникальные элементы, Contains работает за O(1)." },
            new Question { Id = 6,  TopicId = 3,  Type = QuestionType.SingleChoice,   Points = 1, Text = "Метод LINQ, возвращающий первый подходящий элемент или default, если не найден:",     Explanation = "FirstOrDefault() возвращает default(T) вместо исключения." },
            new Question { Id = 7,  TopicId = 4,  Type = QuestionType.SingleChoice,   Points = 1, Text = "Принцип ООП, означающий сокрытие внутреннего состояния объекта:",                    Explanation = "Инкапсуляция — поля скрываются, доступ через свойства/методы." },
            new Question { Id = 8,  TopicId = 5,  Type = QuestionType.SingleChoice,   Points = 1, Text = "Ключевое слово C#, запрещающее переопределение метода в классах-наследниках:",        Explanation = "sealed на методе запрещает дальнейшее переопределение через override." },
            new Question { Id = 9,  TopicId = 6,  Type = QuestionType.SingleChoice,   Points = 1, Text = "Блок кода, выполняющийся всегда — независимо от того, было исключение или нет:",     Explanation = "finally гарантированно выполняется после try/catch." },
            new Question { Id = 10, TopicId = 8,  Type = QuestionType.SingleChoice,   Points = 1, Text = "Принцип D в аббревиатуре SOLID расшифровывается как:",                               Explanation = "Dependency Inversion — зависимость от абстракций, а не от конкретных реализаций." },

            // ── ПМ.02 Базы данных и SQL ────────────────────────────────────────
            new Question { Id = 11, TopicId = 10, Type = QuestionType.SingleChoice,   Points = 1, Text = "Что такое внешний ключ (Foreign Key) в реляционной базе данных?",                    Explanation = "Foreign Key — атрибут таблицы, ссылающийся на Primary Key другой таблицы." },
            new Question { Id = 12, TopicId = 10, Type = QuestionType.SingleChoice,   Points = 1, Text = "Третья нормальная форма (3НФ) требует устранения:",                                  Explanation = "3НФ устраняет транзитивные зависимости не-ключевых атрибутов от ключа." },
            new Question { Id = 13, TopicId = 10, Type = QuestionType.SingleChoice,   Points = 1, Text = "Какая нормальная форма требует, чтобы все неключевые атрибуты зависели от всего первичного ключа, а не его части?", Explanation = "Вторая нормальная форма (2НФ) требует полной функциональной зависимости от ключа." },
            new Question { Id = 14, TopicId = 11, Type = QuestionType.SingleChoice,   Points = 1, Text = "Команда SQL, удаляющая все строки таблицы, но сохраняющая её структуру:",            Explanation = "TRUNCATE TABLE удаляет все строки быстро, структура таблицы остаётся." },
            new Question { Id = 15, TopicId = 11, Type = QuestionType.SingleChoice,   Points = 1, Text = "Что нужно создать для ускорения операций поиска по отдельному столбцу?",             Explanation = "INDEX (индекс) ускоряет SELECT-запросы по индексированным столбцам." },
            new Question { Id = 16, TopicId = 11, Type = QuestionType.MultipleChoice, Points = 2, Text = "Какие из перечисленных команд SQL относятся к DML (Data Manipulation Language)?",    Explanation = "INSERT, UPDATE, DELETE — команды изменения данных (DML). CREATE и DROP — DDL." },
            new Question { Id = 17, TopicId = 12, Type = QuestionType.SingleChoice,   Points = 1, Text = "Какой тип JOIN возвращает все строки из левой таблицы, даже если совпадений нет?",   Explanation = "LEFT JOIN возвращает все строки левой таблицы; для строк без совпадения — NULL." },
            new Question { Id = 18, TopicId = 12, Type = QuestionType.MultipleChoice, Points = 2, Text = "Какие из перечисленных функций являются агрегатными функциями SQL?",                  Explanation = "COUNT, SUM, AVG, MAX, MIN — стандартные агрегатные функции SQL." },
            new Question { Id = 19, TopicId = 13, Type = QuestionType.SingleChoice,   Points = 1, Text = "Что делает метод AsNoTracking() в Entity Framework Core?",                           Explanation = "AsNoTracking() отключает отслеживание изменений — ускоряет запросы только на чтение." },
            new Question { Id = 20, TopicId = 13, Type = QuestionType.SingleChoice,   Points = 1, Text = "Команда CLI для применения ожидающих миграций к базе данных:",                       Explanation = "dotnet ef database update применяет все ещё не применённые миграции." },

            // ── ПМ.03 Web-разработка ──────────────────────────────────────────
            new Question { Id = 21, TopicId = 14, Type = QuestionType.SingleChoice,   Points = 1, Text = "Тег HTML, используемый для создания гиперссылки:",                                   Explanation = "<a href=\"...\"> — тег-якорь для создания ссылок." },
            new Question { Id = 22, TopicId = 14, Type = QuestionType.SingleChoice,   Points = 1, Text = "CSS-свойство для изменения цвета текста элемента:",                                   Explanation = "color задаёт цвет текста; background-color — цвет фона." },
            new Question { Id = 23, TopicId = 14, Type = QuestionType.MultipleChoice, Points = 2, Text = "Какие из перечисленных являются семантическими тегами HTML5?",                        Explanation = "<header>, <nav>, <article>, <footer> — семантические теги HTML5." },
            new Question { Id = 24, TopicId = 15, Type = QuestionType.SingleChoice,   Points = 1, Text = "Метод JavaScript для выбора элемента по CSS-селектору:",                             Explanation = "document.querySelector() возвращает первый элемент, соответствующий CSS-селектору." },
            new Question { Id = 25, TopicId = 15, Type = QuestionType.SingleChoice,   Points = 1, Text = "Ключевое слово JavaScript для объявления переменной, которую нельзя переприсвоить:",  Explanation = "const объявляет константу; значение ссылки нельзя изменить." },
            new Question { Id = 26, TopicId = 15, Type = QuestionType.SingleChoice,   Points = 1, Text = "Что возвращает метод fetch() в JavaScript?",                                         Explanation = "fetch() возвращает Promise, который разрешается в объект Response." },
            new Question { Id = 27, TopicId = 16, Type = QuestionType.SingleChoice,   Points = 1, Text = "HTTP-метод для создания нового ресурса на сервере согласно REST-соглашениям:",        Explanation = "POST используется для создания нового ресурса; GET — для чтения." },
            new Question { Id = 28, TopicId = 16, Type = QuestionType.SingleChoice,   Points = 1, Text = "Атрибут ASP.NET Core для указания, что метод контроллера обрабатывает GET-запрос:",   Explanation = "[HttpGet] указывает, что action-метод реагирует на HTTP GET." },
            new Question { Id = 29, TopicId = 16, Type = QuestionType.MultipleChoice, Points = 2, Text = "Какие HTTP-статус-коды относятся к успешным ответам (2xx)?",                         Explanation = "200 OK, 201 Created, 204 No Content — коды успешных ответов." },
            new Question { Id = 30, TopicId = 14, Type = QuestionType.SingleChoice,   Points = 1, Text = "Какое CSS-свойство управляет моделью расположения элементов — flex или grid?",        Explanation = "display: flex или display: grid — свойство display выбирает модель расположения." },

            // ── ПМ.04 Операционные системы и сети ────────────────────────────
            new Question { Id = 31, TopicId = 17, Type = QuestionType.SingleChoice,   Points = 1, Text = "Команда Linux для отображения содержимого текущего каталога:",                        Explanation = "ls выводит список файлов и каталогов; ls -la — с подробностями." },
            new Question { Id = 32, TopicId = 17, Type = QuestionType.SingleChoice,   Points = 1, Text = "Что означает аббревиатура ОС (операционная система)?",                              Explanation = "ОС — системное ПО, управляющее аппаратурой и обеспечивающее запуск программ." },
            new Question { Id = 33, TopicId = 17, Type = QuestionType.SingleChoice,   Points = 1, Text = "Какой планировщик процессов даёт каждому процессу одинаковое время CPU по очереди?",  Explanation = "Round Robin — каждый процесс получает квант времени, затем ставится в конец очереди." },
            new Question { Id = 34, TopicId = 17, Type = QuestionType.MultipleChoice, Points = 2, Text = "Какие из перечисленных являются командами навигации по файловой системе Linux?",      Explanation = "cd (смена каталога), ls (список), pwd (текущий каталог) — команды навигации." },
            new Question { Id = 35, TopicId = 17, Type = QuestionType.SingleChoice,   Points = 1, Text = "Что такое виртуальная память в операционной системе?",                               Explanation = "Виртуальная память расширяет ОЗУ за счёт дисковой подкачки (файл подкачки/swap)." },
            new Question { Id = 36, TopicId = 18, Type = QuestionType.SingleChoice,   Points = 1, Text = "На каком уровне модели OSI работает IP-протокол?",                                   Explanation = "IP работает на сетевом уровне (3-й уровень модели OSI)." },
            new Question { Id = 37, TopicId = 18, Type = QuestionType.SingleChoice,   Points = 1, Text = "Порт, который по умолчанию использует протокол HTTPS:",                              Explanation = "HTTPS использует порт 443; HTTP — порт 80." },
            new Question { Id = 38, TopicId = 18, Type = QuestionType.SingleChoice,   Points = 1, Text = "Что такое DNS (Domain Name System)?",                                                Explanation = "DNS — система, преобразующая доменные имена в IP-адреса и наоборот." },
            new Question { Id = 39, TopicId = 18, Type = QuestionType.MultipleChoice, Points = 2, Text = "Какие протоколы работают на транспортном уровне модели OSI?",                        Explanation = "TCP и UDP — основные протоколы транспортного уровня (4-й уровень OSI)." },
            new Question { Id = 40, TopicId = 18, Type = QuestionType.SingleChoice,   Points = 1, Text = "Чем TCP отличается от UDP?",                                                         Explanation = "TCP гарантирует доставку и порядок пакетов; UDP — быстрее, но без гарантий." },

            // ── ПМ.05 Инструменты разработки ─────────────────────────────────
            new Question { Id = 41, TopicId = 19, Type = QuestionType.SingleChoice,   Points = 1, Text = "Команда Git для создания новой ветки и немедленного переключения на неё:",            Explanation = "git checkout -b <name> или git switch -c <name> создаёт ветку и переключается." },
            new Question { Id = 42, TopicId = 19, Type = QuestionType.MultipleChoice, Points = 2, Text = "Что обычно добавляют в .gitignore в .NET-проекте?",                                  Explanation = "bin/, obj/, .vs/ и файлы с секретами (.env) не нужны в репозитории." },
            new Question { Id = 43, TopicId = 19, Type = QuestionType.SingleChoice,   Points = 1, Text = "Команда Git для объединения изменений из указанной ветки в текущую:",                 Explanation = "git merge <branch> вливает изменения из указанной ветки в текущую." },
            new Question { Id = 44, TopicId = 19, Type = QuestionType.SingleChoice,   Points = 1, Text = "Что делает команда git stash?",                                                       Explanation = "git stash временно сохраняет незакоммиченные изменения, очищая рабочий каталог." },
            new Question { Id = 45, TopicId = 20, Type = QuestionType.SingleChoice,   Points = 1, Text = "Атрибут xUnit для запуска параметризованных тестов с несколькими наборами данных:",  Explanation = "[Theory] с [InlineData] запускает один тест с разными входными значениями." },
            new Question { Id = 46, TopicId = 20, Type = QuestionType.SingleChoice,   Points = 1, Text = "Паттерн AAA в тестировании: Arrange — Act — Assert означает:",                       Explanation = "Подготовить данные, выполнить проверяемое действие, проверить результат." },
            new Question { Id = 47, TopicId = 20, Type = QuestionType.SingleChoice,   Points = 1, Text = "Что тестирует юнит-тест (unit test)?",                                               Explanation = "Юнит-тест проверяет наименьшую изолированную единицу кода — метод или класс." },
            new Question { Id = 48, TopicId = 21, Type = QuestionType.SingleChoice,   Points = 1, Text = "Что такое Docker Image (образ Docker)?",                                             Explanation = "Docker Image — неизменяемый шаблон, из которого запускаются контейнеры." },
            new Question { Id = 49, TopicId = 21, Type = QuestionType.SingleChoice,   Points = 1, Text = "Команда для запуска контейнера из образа:",                                          Explanation = "docker run <image> создаёт и запускает новый контейнер из указанного образа." },
            new Question { Id = 50, TopicId = 21, Type = QuestionType.SingleChoice,   Points = 1, Text = "Для чего используется файл docker-compose.yml?",                                     Explanation = "docker-compose.yml описывает и запускает многоконтейнерные приложения одной командой." }
        );

        // ── Answers ───────────────────────────────────────────────────────────
        mb.Entity<Answer>().HasData(
            // Q1 — Дискретность
            new Answer { Id = 1,   QuestionId = 1,  Text = "Дискретность",                          IsCorrect = true  },
            new Answer { Id = 2,   QuestionId = 1,  Text = "Конечность",                            IsCorrect = false },
            new Answer { Id = 3,   QuestionId = 1,  Text = "Определённость",                        IsCorrect = false },
            new Answer { Id = 4,   QuestionId = 1,  Text = "Массовость",                            IsCorrect = false },
            // Q2 — Конечность
            new Answer { Id = 5,   QuestionId = 2,  Text = "Конечность",                            IsCorrect = true  },
            new Answer { Id = 6,   QuestionId = 2,  Text = "Результативность",                      IsCorrect = false },
            new Answer { Id = 7,   QuestionId = 2,  Text = "Массовость",                            IsCorrect = false },
            new Answer { Id = 8,   QuestionId = 2,  Text = "Дискретность",                          IsCorrect = false },
            // Q3 — long
            new Answer { Id = 9,   QuestionId = 3,  Text = "int",                                   IsCorrect = false },
            new Answer { Id = 10,  QuestionId = 3,  Text = "long",                                  IsCorrect = true  },
            new Answer { Id = 11,  QuestionId = 3,  Text = "float",                                 IsCorrect = false },
            new Answer { Id = 12,  QuestionId = 3,  Text = "double",                                IsCorrect = false },
            // Q4 — value types (multiple)
            new Answer { Id = 13,  QuestionId = 4,  Text = "int",                                   IsCorrect = true  },
            new Answer { Id = 14,  QuestionId = 4,  Text = "string",                                IsCorrect = false },
            new Answer { Id = 15,  QuestionId = 4,  Text = "bool",                                  IsCorrect = true  },
            new Answer { Id = 16,  QuestionId = 4,  Text = "double",                                IsCorrect = true  },
            new Answer { Id = 17,  QuestionId = 4,  Text = "object",                                IsCorrect = false },
            // Q5 — HashSet
            new Answer { Id = 18,  QuestionId = 5,  Text = "List<T>",                               IsCorrect = false },
            new Answer { Id = 19,  QuestionId = 5,  Text = "HashSet<T>",                            IsCorrect = true  },
            new Answer { Id = 20,  QuestionId = 5,  Text = "Queue<T>",                              IsCorrect = false },
            new Answer { Id = 21,  QuestionId = 5,  Text = "Stack<T>",                              IsCorrect = false },
            // Q6 — FirstOrDefault
            new Answer { Id = 22,  QuestionId = 6,  Text = "First()",                               IsCorrect = false },
            new Answer { Id = 23,  QuestionId = 6,  Text = "FirstOrDefault()",                      IsCorrect = true  },
            new Answer { Id = 24,  QuestionId = 6,  Text = "Single()",                              IsCorrect = false },
            new Answer { Id = 25,  QuestionId = 6,  Text = "Find()",                                IsCorrect = false },
            // Q7 — Инкапсуляция
            new Answer { Id = 26,  QuestionId = 7,  Text = "Наследование",                          IsCorrect = false },
            new Answer { Id = 27,  QuestionId = 7,  Text = "Полиморфизм",                           IsCorrect = false },
            new Answer { Id = 28,  QuestionId = 7,  Text = "Инкапсуляция",                          IsCorrect = true  },
            new Answer { Id = 29,  QuestionId = 7,  Text = "Абстракция",                            IsCorrect = false },
            // Q8 — sealed
            new Answer { Id = 30,  QuestionId = 8,  Text = "abstract",                              IsCorrect = false },
            new Answer { Id = 31,  QuestionId = 8,  Text = "sealed",                                IsCorrect = true  },
            new Answer { Id = 32,  QuestionId = 8,  Text = "static",                                IsCorrect = false },
            new Answer { Id = 33,  QuestionId = 8,  Text = "readonly",                              IsCorrect = false },
            // Q9 — finally
            new Answer { Id = 34,  QuestionId = 9,  Text = "try",                                   IsCorrect = false },
            new Answer { Id = 35,  QuestionId = 9,  Text = "catch",                                 IsCorrect = false },
            new Answer { Id = 36,  QuestionId = 9,  Text = "finally",                               IsCorrect = true  },
            new Answer { Id = 37,  QuestionId = 9,  Text = "when",                                  IsCorrect = false },
            // Q10 — Dependency Inversion
            new Answer { Id = 38,  QuestionId = 10, Text = "Single Responsibility",                 IsCorrect = false },
            new Answer { Id = 39,  QuestionId = 10, Text = "Open/Closed",                           IsCorrect = false },
            new Answer { Id = 40,  QuestionId = 10, Text = "Dependency Inversion",                  IsCorrect = true  },
            new Answer { Id = 41,  QuestionId = 10, Text = "Interface Segregation",                 IsCorrect = false },
            // Q11 — Foreign Key
            new Answer { Id = 42,  QuestionId = 11, Text = "Уникальный идентификатор строки",       IsCorrect = false },
            new Answer { Id = 43,  QuestionId = 11, Text = "Ссылка на первичный ключ другой таблицы", IsCorrect = true },
            new Answer { Id = 44,  QuestionId = 11, Text = "Индекс для ускорения поиска",           IsCorrect = false },
            new Answer { Id = 45,  QuestionId = 11, Text = "Ограничение уникальности значений",     IsCorrect = false },
            // Q12 — 3НФ
            new Answer { Id = 46,  QuestionId = 12, Text = "Повторяющихся групп",                   IsCorrect = false },
            new Answer { Id = 47,  QuestionId = 12, Text = "Частичных зависимостей",                IsCorrect = false },
            new Answer { Id = 48,  QuestionId = 12, Text = "Транзитивных зависимостей",             IsCorrect = true  },
            new Answer { Id = 49,  QuestionId = 12, Text = "Многозначных зависимостей",             IsCorrect = false },
            // Q13 — 2НФ
            new Answer { Id = 50,  QuestionId = 13, Text = "Первая нормальная форма (1НФ)",         IsCorrect = false },
            new Answer { Id = 51,  QuestionId = 13, Text = "Вторая нормальная форма (2НФ)",         IsCorrect = true  },
            new Answer { Id = 52,  QuestionId = 13, Text = "Третья нормальная форма (3НФ)",         IsCorrect = false },
            new Answer { Id = 53,  QuestionId = 13, Text = "Нормальная форма Бойса-Кодда (BCNF)",   IsCorrect = false },
            // Q14 — TRUNCATE
            new Answer { Id = 54,  QuestionId = 14, Text = "DROP TABLE",                            IsCorrect = false },
            new Answer { Id = 55,  QuestionId = 14, Text = "TRUNCATE TABLE",                        IsCorrect = true  },
            new Answer { Id = 56,  QuestionId = 14, Text = "DELETE FROM ... WHERE 1=1",             IsCorrect = false },
            new Answer { Id = 57,  QuestionId = 14, Text = "REMOVE TABLE",                          IsCorrect = false },
            // Q15 — INDEX
            new Answer { Id = 58,  QuestionId = 15, Text = "CONSTRAINT",                            IsCorrect = false },
            new Answer { Id = 59,  QuestionId = 15, Text = "INDEX",                                 IsCorrect = true  },
            new Answer { Id = 60,  QuestionId = 15, Text = "TRIGGER",                               IsCorrect = false },
            new Answer { Id = 61,  QuestionId = 15, Text = "VIEW",                                  IsCorrect = false },
            // Q16 — DML (multiple)
            new Answer { Id = 62,  QuestionId = 16, Text = "INSERT",                                IsCorrect = true  },
            new Answer { Id = 63,  QuestionId = 16, Text = "UPDATE",                                IsCorrect = true  },
            new Answer { Id = 64,  QuestionId = 16, Text = "CREATE",                                IsCorrect = false },
            new Answer { Id = 65,  QuestionId = 16, Text = "DELETE",                                IsCorrect = true  },
            new Answer { Id = 66,  QuestionId = 16, Text = "DROP",                                  IsCorrect = false },
            // Q17 — LEFT JOIN
            new Answer { Id = 67,  QuestionId = 17, Text = "INNER JOIN",                            IsCorrect = false },
            new Answer { Id = 68,  QuestionId = 17, Text = "LEFT JOIN",                             IsCorrect = true  },
            new Answer { Id = 69,  QuestionId = 17, Text = "FULL OUTER JOIN",                       IsCorrect = false },
            new Answer { Id = 70,  QuestionId = 17, Text = "CROSS JOIN",                            IsCorrect = false },
            // Q18 — агрегатные функции (multiple)
            new Answer { Id = 71,  QuestionId = 18, Text = "COUNT",                                 IsCorrect = true  },
            new Answer { Id = 72,  QuestionId = 18, Text = "SUM",                                   IsCorrect = true  },
            new Answer { Id = 73,  QuestionId = 18, Text = "CONCAT",                                IsCorrect = false },
            new Answer { Id = 74,  QuestionId = 18, Text = "AVG",                                   IsCorrect = true  },
            new Answer { Id = 75,  QuestionId = 18, Text = "UPPER",                                 IsCorrect = false },
            // Q19 — AsNoTracking
            new Answer { Id = 76,  QuestionId = 19, Text = "Отключает ленивую загрузку",            IsCorrect = false },
            new Answer { Id = 77,  QuestionId = 19, Text = "Отключает отслеживание изменений",      IsCorrect = true  },
            new Answer { Id = 78,  QuestionId = 19, Text = "Запрещает операции записи",             IsCorrect = false },
            new Answer { Id = 79,  QuestionId = 19, Text = "Возвращает данные без JOIN",            IsCorrect = false },
            // Q20 — dotnet ef database update
            new Answer { Id = 80,  QuestionId = 20, Text = "dotnet ef migrations add",             IsCorrect = false },
            new Answer { Id = 81,  QuestionId = 20, Text = "dotnet ef database update",            IsCorrect = true  },
            new Answer { Id = 82,  QuestionId = 20, Text = "dotnet ef migrations remove",          IsCorrect = false },
            new Answer { Id = 83,  QuestionId = 20, Text = "dotnet build",                         IsCorrect = false },
            // Q21 — тег <a>
            new Answer { Id = 84,  QuestionId = 21, Text = "<link>",                               IsCorrect = false },
            new Answer { Id = 85,  QuestionId = 21, Text = "<a>",                                  IsCorrect = true  },
            new Answer { Id = 86,  QuestionId = 21, Text = "<href>",                               IsCorrect = false },
            new Answer { Id = 87,  QuestionId = 21, Text = "<url>",                                IsCorrect = false },
            // Q22 — color
            new Answer { Id = 88,  QuestionId = 22, Text = "font-color",                           IsCorrect = false },
            new Answer { Id = 89,  QuestionId = 22, Text = "text-color",                           IsCorrect = false },
            new Answer { Id = 90,  QuestionId = 22, Text = "color",                                IsCorrect = true  },
            new Answer { Id = 91,  QuestionId = 22, Text = "background-color",                     IsCorrect = false },
            // Q23 — семантические теги HTML5 (multiple)
            new Answer { Id = 92,  QuestionId = 23, Text = "<header>",                             IsCorrect = true  },
            new Answer { Id = 93,  QuestionId = 23, Text = "<nav>",                                IsCorrect = true  },
            new Answer { Id = 94,  QuestionId = 23, Text = "<div>",                                IsCorrect = false },
            new Answer { Id = 95,  QuestionId = 23, Text = "<article>",                            IsCorrect = true  },
            new Answer { Id = 96,  QuestionId = 23, Text = "<span>",                               IsCorrect = false },
            // Q24 — querySelector
            new Answer { Id = 97,  QuestionId = 24, Text = "document.getElementById()",            IsCorrect = false },
            new Answer { Id = 98,  QuestionId = 24, Text = "document.querySelector()",             IsCorrect = true  },
            new Answer { Id = 99,  QuestionId = 24, Text = "document.getElement()",                IsCorrect = false },
            new Answer { Id = 100, QuestionId = 24, Text = "document.selectElement()",             IsCorrect = false },
            // Q25 — const
            new Answer { Id = 101, QuestionId = 25, Text = "var",                                  IsCorrect = false },
            new Answer { Id = 102, QuestionId = 25, Text = "let",                                  IsCorrect = false },
            new Answer { Id = 103, QuestionId = 25, Text = "const",                                IsCorrect = true  },
            new Answer { Id = 104, QuestionId = 25, Text = "static",                               IsCorrect = false },
            // Q26 — fetch возвращает Promise
            new Answer { Id = 105, QuestionId = 26, Text = "JSON-объект",                          IsCorrect = false },
            new Answer { Id = 106, QuestionId = 26, Text = "Promise",                              IsCorrect = true  },
            new Answer { Id = 107, QuestionId = 26, Text = "Observable",                           IsCorrect = false },
            new Answer { Id = 108, QuestionId = 26, Text = "Callback",                             IsCorrect = false },
            // Q27 — POST для создания
            new Answer { Id = 109, QuestionId = 27, Text = "GET",                                  IsCorrect = false },
            new Answer { Id = 110, QuestionId = 27, Text = "POST",                                 IsCorrect = true  },
            new Answer { Id = 111, QuestionId = 27, Text = "DELETE",                               IsCorrect = false },
            new Answer { Id = 112, QuestionId = 27, Text = "PATCH",                                IsCorrect = false },
            // Q28 — [HttpGet]
            new Answer { Id = 113, QuestionId = 28, Text = "[GetMethod]",                          IsCorrect = false },
            new Answer { Id = 114, QuestionId = 28, Text = "[HttpGet]",                            IsCorrect = true  },
            new Answer { Id = 115, QuestionId = 28, Text = "[Route(\"GET\")]",                     IsCorrect = false },
            new Answer { Id = 116, QuestionId = 28, Text = "[ActionGet]",                          IsCorrect = false },
            // Q29 — 2xx статусы (multiple)
            new Answer { Id = 117, QuestionId = 29, Text = "200 OK",                               IsCorrect = true  },
            new Answer { Id = 118, QuestionId = 29, Text = "201 Created",                          IsCorrect = true  },
            new Answer { Id = 119, QuestionId = 29, Text = "301 Moved Permanently",                IsCorrect = false },
            new Answer { Id = 120, QuestionId = 29, Text = "204 No Content",                       IsCorrect = true  },
            new Answer { Id = 121, QuestionId = 29, Text = "404 Not Found",                        IsCorrect = false },
            // Q30 — display
            new Answer { Id = 122, QuestionId = 30, Text = "layout",                               IsCorrect = false },
            new Answer { Id = 123, QuestionId = 30, Text = "display",                              IsCorrect = true  },
            new Answer { Id = 124, QuestionId = 30, Text = "position",                             IsCorrect = false },
            new Answer { Id = 125, QuestionId = 30, Text = "align",                                IsCorrect = false },
            // Q31 — ls
            new Answer { Id = 126, QuestionId = 31, Text = "dir",                                  IsCorrect = false },
            new Answer { Id = 127, QuestionId = 31, Text = "ls",                                   IsCorrect = true  },
            new Answer { Id = 128, QuestionId = 31, Text = "show",                                 IsCorrect = false },
            new Answer { Id = 129, QuestionId = 31, Text = "list",                                 IsCorrect = false },
            // Q32 — ОС
            new Answer { Id = 130, QuestionId = 32, Text = "Прикладная программа для работы с текстом",                    IsCorrect = false },
            new Answer { Id = 131, QuestionId = 32, Text = "Системное ПО, управляющее аппаратурой и запуском программ",    IsCorrect = true  },
            new Answer { Id = 132, QuestionId = 32, Text = "База данных системных настроек",                               IsCorrect = false },
            new Answer { Id = 133, QuestionId = 32, Text = "Антивирусное программное обеспечение",                         IsCorrect = false },
            // Q33 — Round Robin
            new Answer { Id = 134, QuestionId = 33, Text = "FIFO (First In First Out)",            IsCorrect = false },
            new Answer { Id = 135, QuestionId = 33, Text = "Round Robin",                          IsCorrect = true  },
            new Answer { Id = 136, QuestionId = 33, Text = "Priority Scheduling",                  IsCorrect = false },
            new Answer { Id = 137, QuestionId = 33, Text = "Shortest Job First",                   IsCorrect = false },
            // Q34 — навигационные команды Linux (multiple)
            new Answer { Id = 138, QuestionId = 34, Text = "cd",                                   IsCorrect = true  },
            new Answer { Id = 139, QuestionId = 34, Text = "ls",                                   IsCorrect = true  },
            new Answer { Id = 140, QuestionId = 34, Text = "pwd",                                  IsCorrect = true  },
            new Answer { Id = 141, QuestionId = 34, Text = "rm",                                   IsCorrect = false },
            new Answer { Id = 142, QuestionId = 34, Text = "kill",                                 IsCorrect = false },
            // Q35 — виртуальная память
            new Answer { Id = 143, QuestionId = 35, Text = "Оперативная память высокой скорости",                     IsCorrect = false },
            new Answer { Id = 144, QuestionId = 35, Text = "Расширение ОЗУ за счёт дискового пространства (swap)",    IsCorrect = true  },
            new Answer { Id = 145, QuestionId = 35, Text = "Кэш процессора",                                          IsCorrect = false },
            new Answer { Id = 146, QuestionId = 35, Text = "Сетевое хранилище, подключённое по NFS",                  IsCorrect = false },
            // Q36 — сетевой уровень IP
            new Answer { Id = 147, QuestionId = 36, Text = "Физический (1-й)",                     IsCorrect = false },
            new Answer { Id = 148, QuestionId = 36, Text = "Канальный (2-й)",                      IsCorrect = false },
            new Answer { Id = 149, QuestionId = 36, Text = "Сетевой (3-й)",                        IsCorrect = true  },
            new Answer { Id = 150, QuestionId = 36, Text = "Транспортный (4-й)",                   IsCorrect = false },
            // Q37 — порт HTTPS 443
            new Answer { Id = 151, QuestionId = 37, Text = "80",                                   IsCorrect = false },
            new Answer { Id = 152, QuestionId = 37, Text = "443",                                  IsCorrect = true  },
            new Answer { Id = 153, QuestionId = 37, Text = "8080",                                 IsCorrect = false },
            new Answer { Id = 154, QuestionId = 37, Text = "22",                                   IsCorrect = false },
            // Q38 — DNS
            new Answer { Id = 155, QuestionId = 38, Text = "Протокол шифрования трафика",                              IsCorrect = false },
            new Answer { Id = 156, QuestionId = 38, Text = "Система преобразования доменных имён в IP-адреса",         IsCorrect = true  },
            new Answer { Id = 157, QuestionId = 38, Text = "Межсетевой экран",                                         IsCorrect = false },
            new Answer { Id = 158, QuestionId = 38, Text = "Служба назначения IP-адресов (аналог DHCP)",               IsCorrect = false },
            // Q39 — TCP и UDP (multiple)
            new Answer { Id = 159, QuestionId = 39, Text = "TCP",                                  IsCorrect = true  },
            new Answer { Id = 160, QuestionId = 39, Text = "UDP",                                  IsCorrect = true  },
            new Answer { Id = 161, QuestionId = 39, Text = "IP",                                   IsCorrect = false },
            new Answer { Id = 162, QuestionId = 39, Text = "HTTP",                                 IsCorrect = false },
            // Q40 — TCP vs UDP
            new Answer { Id = 163, QuestionId = 40, Text = "TCP быстрее UDP, т.к. не устанавливает соединение",        IsCorrect = false },
            new Answer { Id = 164, QuestionId = 40, Text = "TCP гарантирует доставку; UDP — быстрее, но без гарантий", IsCorrect = true  },
            new Answer { Id = 165, QuestionId = 40, Text = "TCP работает без IP, UDP требует IP",                      IsCorrect = false },
            new Answer { Id = 166, QuestionId = 40, Text = "Отличий нет, это одно и то же",                            IsCorrect = false },
            // Q41 — git checkout -b
            new Answer { Id = 167, QuestionId = 41, Text = "git branch && git switch",             IsCorrect = false },
            new Answer { Id = 168, QuestionId = 41, Text = "git checkout -b",                      IsCorrect = true  },
            new Answer { Id = 169, QuestionId = 41, Text = "git new branch",                       IsCorrect = false },
            new Answer { Id = 170, QuestionId = 41, Text = "git create -b",                        IsCorrect = false },
            // Q42 — .gitignore (multiple)
            new Answer { Id = 171, QuestionId = 42, Text = "bin/",                                 IsCorrect = true  },
            new Answer { Id = 172, QuestionId = 42, Text = "obj/",                                 IsCorrect = true  },
            new Answer { Id = 173, QuestionId = 42, Text = "src/",                                 IsCorrect = false },
            new Answer { Id = 174, QuestionId = 42, Text = ".env",                                 IsCorrect = true  },
            new Answer { Id = 175, QuestionId = 42, Text = "README.md",                            IsCorrect = false },
            // Q43 — git merge
            new Answer { Id = 176, QuestionId = 43, Text = "git rebase",                           IsCorrect = false },
            new Answer { Id = 177, QuestionId = 43, Text = "git merge",                            IsCorrect = true  },
            new Answer { Id = 178, QuestionId = 43, Text = "git pull",                             IsCorrect = false },
            new Answer { Id = 179, QuestionId = 43, Text = "git fetch",                            IsCorrect = false },
            // Q44 — git stash
            new Answer { Id = 180, QuestionId = 44, Text = "Удаляет последний коммит из истории",                              IsCorrect = false },
            new Answer { Id = 181, QuestionId = 44, Text = "Временно сохраняет незакоммиченные изменения",                     IsCorrect = true  },
            new Answer { Id = 182, QuestionId = 44, Text = "Синхронизирует локальный репозиторий с удалённым",                 IsCorrect = false },
            new Answer { Id = 183, QuestionId = 44, Text = "Создаёт новую ветку из текущих изменений",                        IsCorrect = false },
            // Q45 — [Theory]
            new Answer { Id = 184, QuestionId = 45, Text = "[Fact]",                               IsCorrect = false },
            new Answer { Id = 185, QuestionId = 45, Text = "[Theory]",                             IsCorrect = true  },
            new Answer { Id = 186, QuestionId = 45, Text = "[Test]",                               IsCorrect = false },
            new Answer { Id = 187, QuestionId = 45, Text = "[DataTest]",                           IsCorrect = false },
            // Q46 — AAA
            new Answer { Id = 188, QuestionId = 46, Text = "Выполни, проверь, задокументируй",                                         IsCorrect = false },
            new Answer { Id = 189, QuestionId = 46, Text = "Подготовь данные, выполни действие, проверь результат",                    IsCorrect = true  },
            new Answer { Id = 190, QuestionId = 46, Text = "Авторизуй, аутентифицируй, авторизуй снова",                              IsCorrect = false },
            new Answer { Id = 191, QuestionId = 46, Text = "Создай, прочитай, обнови",                                               IsCorrect = false },
            // Q47 — юнит-тест
            new Answer { Id = 192, QuestionId = 47, Text = "Всё приложение целиком",                                   IsCorrect = false },
            new Answer { Id = 193, QuestionId = 47, Text = "Наименьшую изолированную единицу кода — метод или класс",  IsCorrect = true  },
            new Answer { Id = 194, QuestionId = 47, Text = "Взаимодействие нескольких компонентов системы",            IsCorrect = false },
            new Answer { Id = 195, QuestionId = 47, Text = "Интерфейс с точки зрения пользователя (UI)",               IsCorrect = false },
            // Q48 — Docker Image
            new Answer { Id = 196, QuestionId = 48, Text = "Запущенный экземпляр контейнера",                          IsCorrect = false },
            new Answer { Id = 197, QuestionId = 48, Text = "Неизменяемый шаблон для создания контейнеров",             IsCorrect = true  },
            new Answer { Id = 198, QuestionId = 48, Text = "Файл конфигурации Docker Compose",                         IsCorrect = false },
            new Answer { Id = 199, QuestionId = 48, Text = "Хранилище образов (Docker Hub)",                           IsCorrect = false },
            // Q49 — docker run
            new Answer { Id = 200, QuestionId = 49, Text = "docker start",                         IsCorrect = false },
            new Answer { Id = 201, QuestionId = 49, Text = "docker run",                           IsCorrect = true  },
            new Answer { Id = 202, QuestionId = 49, Text = "docker exec",                          IsCorrect = false },
            new Answer { Id = 203, QuestionId = 49, Text = "docker build",                         IsCorrect = false },
            // Q50 — docker-compose.yml
            new Answer { Id = 204, QuestionId = 50, Text = "Хранит переменные окружения контейнера",                                       IsCorrect = false },
            new Answer { Id = 205, QuestionId = 50, Text = "Описывает и запускает многоконтейнерные приложения одной командой",            IsCorrect = true  },
            new Answer { Id = 206, QuestionId = 50, Text = "Инструкция по сборке одного Docker-образа",                                    IsCorrect = false },
            new Answer { Id = 207, QuestionId = 50, Text = "Конфигурационный файл реестра образов",                                        IsCorrect = false }
        );
    }
}
