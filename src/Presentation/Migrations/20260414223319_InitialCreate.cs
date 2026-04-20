using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EduMethodApp.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AiCache",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    PromptHash = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    Prompt = table.Column<string>(type: "TEXT", nullable: false),
                    Response = table.Column<string>(type: "TEXT", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AiCache", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Modules",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Title = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: false),
                    IconPath = table.Column<string>(type: "TEXT", nullable: false),
                    OrderIndex = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Modules", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Email = table.Column<string>(type: "TEXT", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Sections",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ModuleId = table.Column<int>(type: "INTEGER", nullable: false),
                    Title = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    OrderIndex = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sections", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Sections_Modules_ModuleId",
                        column: x => x.ModuleId,
                        principalTable: "Modules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Topics",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    SectionId = table.Column<int>(type: "INTEGER", nullable: false),
                    Title = table.Column<string>(type: "TEXT", maxLength: 300, nullable: false),
                    Content = table.Column<string>(type: "TEXT", nullable: false),
                    ContentFormat = table.Column<int>(type: "INTEGER", nullable: false),
                    OrderIndex = table.Column<int>(type: "INTEGER", nullable: false),
                    EstimatedMinutes = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Topics", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Topics_Sections_SectionId",
                        column: x => x.SectionId,
                        principalTable: "Sections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Questions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    TopicId = table.Column<int>(type: "INTEGER", nullable: false),
                    Text = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false),
                    Type = table.Column<int>(type: "INTEGER", nullable: false),
                    Explanation = table.Column<string>(type: "TEXT", nullable: true),
                    Points = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Questions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Questions_Topics_TopicId",
                        column: x => x.TopicId,
                        principalTable: "Topics",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TestResults",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    UserId = table.Column<int>(type: "INTEGER", nullable: false),
                    TopicId = table.Column<int>(type: "INTEGER", nullable: false),
                    Score = table.Column<int>(type: "INTEGER", nullable: false),
                    MaxScore = table.Column<int>(type: "INTEGER", nullable: false),
                    DurationSeconds = table.Column<int>(type: "INTEGER", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TestResults", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TestResults_Topics_TopicId",
                        column: x => x.TopicId,
                        principalTable: "Topics",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TestResults_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Answers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    QuestionId = table.Column<int>(type: "INTEGER", nullable: false),
                    Text = table.Column<string>(type: "TEXT", nullable: false),
                    IsCorrect = table.Column<bool>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Answers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Answers_Questions_QuestionId",
                        column: x => x.QuestionId,
                        principalTable: "Questions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UserAnswers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    TestResultId = table.Column<int>(type: "INTEGER", nullable: false),
                    QuestionId = table.Column<int>(type: "INTEGER", nullable: false),
                    SelectedAnswerIds = table.Column<string>(type: "TEXT", nullable: false),
                    IsCorrect = table.Column<bool>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserAnswers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserAnswers_Questions_QuestionId",
                        column: x => x.QuestionId,
                        principalTable: "Questions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_UserAnswers_TestResults_TestResultId",
                        column: x => x.TestResultId,
                        principalTable: "TestResults",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Modules",
                columns: new[] { "Id", "CreatedAt", "Description", "IconPath", "OrderIndex", "Title", "UpdatedAt" },
                values: new object[,]
                {
                    { 1, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9584), "Алгоритмизация, ООП, C#, паттерны проектирования.", "code", 1, "ПМ.01 Разработка программных модулей", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9584) },
                    { 2, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9589), "Реляционные БД, SQL, ORM и Entity Framework Core.", "database", 2, "ПМ.02 Базы данных и SQL", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9589) },
                    { 3, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9590), "HTML, CSS, JavaScript, ASP.NET Core, REST API.", "web", 3, "ПМ.03 Web-разработка", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9590) },
                    { 4, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9591), "Архитектура ОС, командная строка, сетевые протоколы.", "server", 4, "ПМ.04 Операционные системы и сети", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9591) },
                    { 5, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9592), "Git, тестирование, CI/CD, Docker, принципы SOLID.", "tools", 5, "ПМ.05 Инструменты разработки", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9592) }
                });

            migrationBuilder.InsertData(
                table: "Users",
                columns: new[] { "Id", "CreatedAt", "Email", "Name", "UpdatedAt" },
                values: new object[] { 1, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9480), "student@edu.local", "Студент", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9482) });

            migrationBuilder.InsertData(
                table: "Sections",
                columns: new[] { "Id", "CreatedAt", "ModuleId", "OrderIndex", "Title", "UpdatedAt" },
                values: new object[,]
                {
                    { 1, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9613), 1, 1, "Основы алгоритмизации", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9613) },
                    { 2, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9616), 1, 2, "Объектно-ориентированное программирование", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9616) },
                    { 3, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9617), 1, 3, "Язык C# и .NET", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9617) },
                    { 4, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9618), 1, 4, "Паттерны проектирования", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9618) },
                    { 5, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9619), 2, 1, "Реляционные базы данных", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9619) },
                    { 6, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9620), 2, 2, "Язык SQL", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9620) },
                    { 7, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9620), 2, 3, "ORM и Entity Framework Core", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9621) },
                    { 8, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9621), 3, 1, "Основы HTML и CSS", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9622) },
                    { 9, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9622), 3, 2, "JavaScript", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9623) },
                    { 10, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9623), 3, 3, "ASP.NET Core и REST", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9624) },
                    { 11, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9624), 4, 1, "Операционные системы", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9625) },
                    { 12, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9625), 4, 2, "Компьютерные сети", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9625) },
                    { 13, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9626), 5, 1, "Git и контроль версий", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9626) },
                    { 14, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9627), 5, 2, "Тестирование ПО", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9627) },
                    { 15, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9628), 5, 3, "Docker и CI/CD", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9628) }
                });

            migrationBuilder.InsertData(
                table: "Topics",
                columns: new[] { "Id", "Content", "ContentFormat", "CreatedAt", "EstimatedMinutes", "OrderIndex", "SectionId", "Title", "UpdatedAt" },
                values: new object[,]
                {
                    { 1, "## Понятие алгоритма\n\n**Алгоритм** — конечная последовательность чётко определённых инструкций, ведущая к решению задачи за конечное число шагов.\n\n### Свойства алгоритма\n\n| Свойство | Описание |\n|----------|----------|\n| **Дискретность** | Алгоритм разбит на отдельные шаги |\n| **Определённость** | Каждый шаг однозначно определён |\n| **Конечность** | Завершается за конечное число шагов |\n| **Результативность** | Всегда даёт результат |\n| **Массовость** | Применим для класса однотипных задач |\n\n### Способы записи\n\n1. **Словесный** — описание на естественном языке\n2. **Псевдокод** — формализованный текст\n3. **Блок-схема** — графическое представление (ГОСТ 19.701)\n4. **Язык программирования** — исполняемая запись\n\n```csharp\n// Нахождение максимума двух чисел\nint Max(int a, int b) => a > b ? a : b;\nConsole.WriteLine(Max(7, 3)); // 7\n```", 0, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9651), 15, 1, 1, "Понятие алгоритма и его свойства", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9651) },
                    { 2, "## Типы данных в C#\n\nC# — строго типизированный язык. Каждая переменная имеет тип, известный на этапе компиляции.\n\n### Примитивные (значимые) типы\n\n| Тип | Псевдоним | Размер | Диапазон |\n|-----|-----------|--------|----------|\n| `System.Int32` | `int` | 4 байта | −2 147 483 648 … 2 147 483 647 |\n| `System.Int64` | `long` | 8 байт | ±9.2 × 10¹⁸ |\n| `System.Double` | `double` | 8 байт | ±1.7 × 10³⁰⁸ |\n| `System.Decimal` | `decimal` | 16 байт | 28–29 значащих цифр |\n| `System.Boolean` | `bool` | 1 байт | `true` / `false` |\n| `System.Char` | `char` | 2 байта | Unicode-символ |\n\n### Объявление переменных\n\n```csharp\nint age = 20;\nvar salary = 55_000.50m;  // decimal, вывод типа\nconst double PI = 3.14159;\n\n// Nullable\nint? nullableInt = null;\nstring? nullableStr = null;\n```\n\n### Преобразование типов\n\n```csharp\ndouble d = 3.99;\nint i = (int)d;     // i == 3 (усечение)\n\nbool ok = int.TryParse(\"abc\", out int result); // ok == false\n```", 0, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9655), 20, 2, 1, "Типы данных и переменные в C#", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9656) },
                    { 3, "## Массивы и коллекции в C#\n\n### Массивы\n\n```csharp\nint[] primes = { 2, 3, 5, 7, 11 };\nforeach (var p in primes) Console.WriteLine(p);\n\nint[,] matrix = new int[3, 3]; // Двумерный\n```\n\n### Обобщённые коллекции (System.Collections.Generic)\n\n| Коллекция | Особенность |\n|-----------|-------------|\n| `List<T>` | Динамический массив |\n| `Dictionary<K,V>` | Хэш-таблица ключ → значение |\n| `HashSet<T>` | Множество уникальных элементов |\n| `Queue<T>` | Очередь FIFO |\n| `Stack<T>` | Стек LIFO |\n\n```csharp\nvar list = new List<string> { \"C#\", \"Python\", \"Go\" };\nlist.Add(\"Rust\");\nConsole.WriteLine(list.Count); // 4\n```\n\n### LINQ\n\n```csharp\nint[] numbers = { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 };\n\nvar evenSquares = numbers\n    .Where(n => n % 2 == 0)\n    .Select(n => n * n)\n    .ToList(); // { 4, 16, 36, 64, 100 }\n\nint sum = numbers.Where(n => n > 5).Sum(); // 40\n```", 0, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9657), 25, 3, 1, "Массивы и коллекции", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9657) },
                    { 4, "## Классы и объекты\n\n```csharp\npublic class BankAccount\n{\n    private decimal _balance;\n    public string Owner { get; }\n\n    public BankAccount(string owner, decimal initialBalance)\n    {\n        Owner = owner;\n        _balance = initialBalance;\n    }\n\n    public void Deposit(decimal amount)\n    {\n        if (amount <= 0) throw new ArgumentException(\"Сумма должна быть положительной\");\n        _balance += amount;\n    }\n\n    public bool Withdraw(decimal amount)\n    {\n        if (amount > _balance) return false;\n        _balance -= amount;\n        return true;\n    }\n\n    public decimal GetBalance() => _balance;\n}\n```\n\n### Модификаторы доступа\n\n| Модификатор | Доступ |\n|-------------|--------|\n| `public` | Везде |\n| `private` | Только внутри класса |\n| `protected` | В классе и наследниках |\n| `internal` | Внутри сборки |\n\n### Свойства (Properties)\n\n```csharp\npublic class Person\n{\n    private int _age;\n    public int Age\n    {\n        get => _age;\n        set => _age = value >= 0 ? value : throw new ArgumentOutOfRangeException();\n    }\n    public string Name { get; set; } = string.Empty;\n    public DateTime BirthDate { get; init; }\n}\n```", 0, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9658), 30, 1, 2, "Классы, объекты и инкапсуляция", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9658) },
                    { 5, "## Наследование\n\n```csharp\npublic abstract class Shape\n{\n    public string Color { get; set; } = \"Black\";\n    public abstract double Area();\n    public virtual string Describe() =>\n        $\"{GetType().Name}: площадь = {Area():F2}, цвет = {Color}\";\n}\n\npublic class Circle : Shape\n{\n    public double Radius { get; }\n    public Circle(double r) => Radius = r;\n    public override double Area() => Math.PI * Radius * Radius;\n}\n\npublic class Rectangle : Shape\n{\n    public double Width { get; }\n    public double Height { get; }\n    public Rectangle(double w, double h) { Width = w; Height = h; }\n    public override double Area() => Width * Height;\n}\n```\n\n### Полиморфизм\n\n```csharp\nList<Shape> shapes = new() { new Circle(5), new Rectangle(4, 6) };\nforeach (var s in shapes)\n    Console.WriteLine(s.Describe());\n```\n\n### Интерфейсы\n\n```csharp\npublic interface IDrawable { void Draw(); }\npublic interface ISaveable { void SaveToFile(string path); }\n\npublic class Diagram : IDrawable, ISaveable\n{\n    public void Draw() => Console.WriteLine(\"Рисую...\");\n    public void SaveToFile(string path) => File.WriteAllText(path, \"data\");\n}\n```", 0, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9659), 30, 2, 2, "Наследование и полиморфизм", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9659) },
                    { 6, "## Обработка исключений в C#\n\n```csharp\ntry\n{\n    int[] arr = new int[3];\n    arr[10] = 42; // IndexOutOfRangeException\n}\ncatch (IndexOutOfRangeException ex)\n{\n    Console.WriteLine($\"Выход за пределы: {ex.Message}\");\n}\ncatch (Exception ex) when (ex is not OperationCanceledException)\n{\n    Console.WriteLine($\"Общая ошибка: {ex.Message}\");\n}\nfinally\n{\n    Console.WriteLine(\"Выполняется всегда\");\n}\n```\n\n### Собственные исключения\n\n```csharp\npublic class InsufficientFundsException : Exception\n{\n    public decimal Amount { get; }\n    public InsufficientFundsException(decimal amount)\n        : base($\"Недостаточно средств: требуется {amount:C}\")\n    {\n        Amount = amount;\n    }\n}\n```\n\n### Паттерн Result\n\n```csharp\npublic record Result<T>(bool IsSuccess, T? Value, string? Error)\n{\n    public static Result<T> Ok(T value) => new(true, value, null);\n    public static Result<T> Fail(string error) => new(false, default, error);\n}\n```", 0, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9660), 25, 1, 3, "Обработка исключений", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9660) },
                    { 7, "## Асинхронное программирование\n\n`async/await` позволяет писать неблокирующий код в синхронном стиле.\n\n```csharp\npublic async Task<string> FetchDataAsync(string url)\n{\n    using var client = new HttpClient();\n    return await client.GetStringAsync(url);\n}\n```\n\n### Параллельные задачи\n\n```csharp\nvar t1 = FetchDataAsync(\"https://api.example.com/users\");\nvar t2 = FetchDataAsync(\"https://api.example.com/orders\");\nstring[] results = await Task.WhenAll(t1, t2);\n```\n\n### CancellationToken\n\n```csharp\npublic async Task ProcessAsync(CancellationToken ct)\n{\n    for (int i = 0; i < 100; i++)\n    {\n        ct.ThrowIfCancellationRequested();\n        await Task.Delay(100, ct);\n    }\n}\n\nusing var cts = new CancellationTokenSource(TimeSpan.FromSeconds(3));\ntry { await ProcessAsync(cts.Token); }\ncatch (OperationCanceledException) { Console.WriteLine(\"Отменено\"); }\n```\n\n### Типичные ошибки\n\n```csharp\n// Плохо: блокирует поток, может вызвать deadlock\nvar result = FetchDataAsync(url).Result;\n\n// Хорошо\nvar result = await FetchDataAsync(url);\n\n// Плохо: нельзя поймать исключение\nasync void BadMethod() { ... }\n\n// Хорошо\nasync Task GoodMethod() { ... }\n```", 0, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9661), 35, 2, 3, "Асинхронное программирование async/await", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9661) },
                    { 8, "## Принципы SOLID\n\n### S — Single Responsibility\nКласс должен иметь **одну причину для изменения**.\n\n```csharp\n// Разделяем: данные, репозиторий, отчёт\npublic class Employee { public string Name { get; set; } = \"\"; }\npublic class EmployeeRepository { public void Save(Employee e) { /* ... */ } }\npublic class EmployeeReporter { public string Report(Employee e) => $\"Сотрудник: {e.Name}\"; }\n```\n\n### O — Open/Closed\nОткрыт для **расширения**, закрыт для **изменения**.\n\n```csharp\npublic abstract class Discount { public abstract decimal Apply(decimal price); }\npublic class TenPercent   : Discount { public override decimal Apply(decimal p) => p * 0.9m; }\npublic class SeasonalSale : Discount { public override decimal Apply(decimal p) => p * 0.75m; }\n```\n\n### D — Dependency Inversion\nЗависеть от **абстракций**, а не от конкретных реализаций.\n\n```csharp\n// Плохо\npublic class OrderService { private SqlOrderRepository _repo = new(); }\n\n// Хорошо\npublic class OrderService\n{\n    private readonly IOrderRepository _repo;\n    public OrderService(IOrderRepository repo) => _repo = repo;\n}\n```", 0, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9662), 30, 1, 4, "Принципы SOLID", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9663) },
                    { 9, "## Порождающие паттерны\n\n### Singleton\n\n```csharp\npublic sealed class AppSettings\n{\n    private static readonly Lazy<AppSettings> _instance =\n        new(() => new AppSettings());\n    public static AppSettings Instance => _instance.Value;\n    private AppSettings() { }\n    public string ConnectionString { get; set; } = \"Server=localhost\";\n}\n```\n\n### Factory Method\n\n```csharp\npublic static Logger Create(string type) => type switch\n{\n    \"file\"    => new FileLogger(),\n    \"console\" => new ConsoleLogger(),\n    \"db\"      => new DatabaseLogger(),\n    _          => throw new ArgumentException($\"Неизвестный тип: {type}\")\n};\n```\n\n### Builder (Fluent API)\n\n```csharp\nvar sql = new QueryBuilder()\n    .From(\"Users\")\n    .Where(\"Age >= 18\")\n    .Where(\"IsActive = 1\")\n    .Limit(50)\n    .Build();\n// SELECT * FROM Users WHERE Age >= 18 AND IsActive = 1 LIMIT 50\n```", 0, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9663), 35, 2, 4, "Паттерны проектирования: Creational", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9664) },
                    { 10, "## Реляционная модель\n\n| Термин | Описание |\n|--------|----------|\n| **Таблица** | Двумерная структура: строки × столбцы |\n| **Первичный ключ (PK)** | Уникальный идентификатор строки |\n| **Внешний ключ (FK)** | Ссылка на PK другой таблицы |\n\n### Нормальные формы\n\n**1НФ** — все атрибуты атомарны.\n**2НФ** — 1НФ + все не-ключевые атрибуты зависят от *всего* PK.\n**3НФ** — 2НФ + нет транзитивных зависимостей.\n\n### Типы связей\n\n```\nОдин-ко-многим (1:N)   Студент ──< Оценки\nМногие-ко-многим (M:N) Студенты >─< Курсы (через таблицу-связку)\nОдин-к-одному (1:1)    Пользователь ── Профиль\n```", 0, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9665), 25, 1, 5, "Реляционная модель данных", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9665) },
                    { 11, "## DDL — Data Definition Language\n\n### CREATE TABLE\n\n```sql\nCREATE TABLE Students (\n    Id        INT           PRIMARY KEY IDENTITY(1,1),\n    Name      NVARCHAR(100) NOT NULL,\n    BirthDate DATE,\n    Email     NVARCHAR(200) UNIQUE,\n    GroupId   INT           NOT NULL REFERENCES Groups(Id) ON DELETE CASCADE,\n    GPA       DECIMAL(3,2)  DEFAULT 0.00\n);\n```\n\n### ALTER TABLE\n\n```sql\nALTER TABLE Students ADD Phone NVARCHAR(20);\nALTER TABLE Students ALTER COLUMN Name NVARCHAR(200) NOT NULL;\nALTER TABLE Students DROP COLUMN Phone;\nALTER TABLE Students ADD CONSTRAINT chk_gpa CHECK (GPA BETWEEN 0 AND 5);\n```\n\n### Индексы\n\n```sql\nCREATE INDEX idx_students_email ON Students(Email);\nCREATE UNIQUE INDEX idx_enrollment ON Enrollments(StudentId, CourseId);\n```\n\n### DROP и TRUNCATE\n\n```sql\nDROP TABLE Students;     -- Удалить таблицу со структурой\nTRUNCATE TABLE AuditLog; -- Очистить данные, сохранив структуру\n```", 0, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9666), 35, 1, 6, "DDL: создание и изменение таблиц", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9666) },
                    { 12, "## DML — Data Manipulation Language\n\n### SELECT с JOIN\n\n```sql\nSELECT s.Name, s.GPA, g.Title AS GroupName\nFROM Students s\nJOIN Groups g ON s.GroupId = g.Id\nWHERE s.GPA >= 4.0\nORDER BY s.GPA DESC;\n```\n\n### Типы JOIN\n\n```sql\n-- INNER JOIN — только совпадающие записи\nSELECT s.Name, COUNT(e.Id) AS CoursesCount\nFROM Students s\nINNER JOIN Enrollments e ON s.Id = e.StudentId\nGROUP BY s.Name;\n\n-- LEFT JOIN — все студенты, даже без курсов\nSELECT s.Name, COUNT(e.Id) AS CoursesCount\nFROM Students s\nLEFT JOIN Enrollments e ON s.Id = e.StudentId\nGROUP BY s.Name;\n```\n\n### Агрегаты и GROUP BY\n\n```sql\nSELECT g.Title, COUNT(s.Id) AS Students, AVG(s.GPA) AS AvgGPA\nFROM Groups g\nLEFT JOIN Students s ON s.GroupId = g.Id\nGROUP BY g.Title\nHAVING COUNT(s.Id) > 5\nORDER BY AvgGPA DESC;\n```\n\n### CTE\n\n```sql\nWITH TopStudents AS (\n    SELECT Id, Name, GPA,\n           RANK() OVER (PARTITION BY GroupId ORDER BY GPA DESC) AS Rnk\n    FROM Students\n)\nSELECT * FROM TopStudents WHERE Rnk <= 3;\n```", 0, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9667), 40, 2, 6, "DML: SELECT, JOIN и агрегаты", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9667) },
                    { 13, "## Entity Framework Core\n\nEF Core — ORM для .NET: работа с БД через объекты C#.\n\n### Установка\n\n```bash\ndotnet add package Microsoft.EntityFrameworkCore.SqlServer\ndotnet add package Microsoft.EntityFrameworkCore.Tools\n```\n\n### Модели и DbContext\n\n```csharp\npublic class AppDbContext : DbContext\n{\n    public DbSet<Student> Students => Set<Student>();\n\n    protected override void OnConfiguring(DbContextOptionsBuilder o) =>\n        o.UseSqlServer(\"Server=.;Database=AppDb;Trusted_Connection=True\");\n}\n```\n\n### Миграции\n\n```bash\ndotnet ef migrations add InitialCreate\ndotnet ef database update\ndotnet ef migrations remove\n```\n\n### CRUD\n\n```csharp\n// Create\ndb.Students.Add(new Student { Name = \"Анна\", GroupId = 1 });\nawait db.SaveChangesAsync();\n\n// Read с Include и AsNoTracking\nvar students = await db.Students\n    .Include(s => s.Group)\n    .Where(s => s.Group.Title == \"ИС-21\")\n    .AsNoTracking()\n    .ToListAsync();\n\n// Update\nvar s = await db.Students.FindAsync(1);\nif (s is not null) { s.Name = \"Новое имя\"; await db.SaveChangesAsync(); }\n\n// Delete\nvar del = await db.Students.FindAsync(5);\nif (del is not null) { db.Students.Remove(del); await db.SaveChangesAsync(); }\n```", 0, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9668), 30, 1, 7, "Entity Framework Core — основы", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9668) },
                    { 14, "## HTML5 — HyperText Markup Language\n\n### Базовый шаблон\n\n```html\n<!DOCTYPE html>\n<html lang=\"ru\">\n<head>\n    <meta charset=\"UTF-8\">\n    <meta name=\"viewport\" content=\"width=device-width, initial-scale=1.0\">\n    <title>Моя страница</title>\n</head>\n<body>\n    <header><nav><a href=\"/\">Главная</a></nav></header>\n    <main>\n        <article>\n            <h1>Заголовок</h1>\n            <p>Текст статьи.</p>\n        </article>\n    </main>\n    <footer>© 2025</footer>\n</body>\n</html>\n```\n\n### Семантические теги HTML5\n\n| Тег | Назначение |\n|-----|----------|\n| `<header>` | Шапка |\n| `<nav>` | Навигация |\n| `<main>` | Основное содержимое |\n| `<article>` | Самостоятельный контент |\n| `<aside>` | Боковая панель |\n| `<footer>` | Подвал |", 0, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9669), 25, 1, 8, "HTML5: структура и семантика", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9669) },
                    { 15, "## JavaScript\n\n### Переменные и типы\n\n```javascript\nlet name = 'Иван';\nconst PI = 3.14159;\nconsole.log(typeof name); // 'string'\n```\n\n### Функции\n\n```javascript\nconst add = (a, b) => a + b;\nconst power = (base, exp = 2) => Math.pow(base, exp);\nconsole.log(power(3));     // 9\nconsole.log(power(2, 10)); // 1024\n```\n\n### Массивы и деструктуризация\n\n```javascript\nconst [first, ...rest] = [1, 2, 3, 4, 5];\nconst nums = [1, 2, 3];\nconst more = [...nums, 4, 5]; // [1, 2, 3, 4, 5]\n```\n\n### async/await\n\n```javascript\nasync function loadProfile(id) {\n    try {\n        const res = await fetch(`/api/users/${id}`);\n        const user = await res.json();\n        console.log(user.name);\n    } catch (e) {\n        console.error('Ошибка:', e.message);\n    }\n}\n```", 0, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9670), 35, 1, 9, "JavaScript: основы языка", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9671) },
                    { 16, "## ASP.NET Core REST API\n\n```csharp\nvar builder = WebApplication.CreateBuilder(args);\nbuilder.Services.AddEndpointsApiExplorer();\nbuilder.Services.AddSwaggerGen();\nvar app = builder.Build();\napp.UseSwagger(); app.UseSwaggerUI();\n\napp.MapGet(\"/api/students\", async (AppDbContext db) =>\n    await db.Students.AsNoTracking().ToListAsync());\n\napp.MapGet(\"/api/students/{id}\", async (int id, AppDbContext db) =>\n    await db.Students.FindAsync(id) is Student s\n        ? Results.Ok(s)\n        : Results.NotFound());\n\napp.MapPost(\"/api/students\", async (Student student, AppDbContext db) =>\n{\n    db.Students.Add(student);\n    await db.SaveChangesAsync();\n    return Results.Created($\"/api/students/{student.Id}\", student);\n});\napp.Run();\n```\n\n### HTTP статус-коды\n\n| Код | Значение |\n|-----|----------|\n| 200 OK | Успех |\n| 201 Created | Ресурс создан |\n| 204 No Content | Успех без тела |\n| 404 Not Found | Не найдено |\n| 500 Internal Server Error | Ошибка сервера |", 0, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9671), 40, 1, 10, "ASP.NET Core — REST API", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9672) },
                    { 17, "## Операционные системы\n\nОС управляет аппаратными ресурсами и предоставляет сервисы приложениям.\n\n### Основные функции\n\n- **Управление процессами** — создание, планирование\n- **Управление памятью** — виртуальная память\n- **Файловые системы** — NTFS, ext4, FAT32\n- **Безопасность** — пользователи и права\n\n### PowerShell\n\n```powershell\ncd C:\\Projects\nls                          # Список файлов\nmkdir NewFolder\nGet-Process                 # Список процессов\nipconfig                    # IP-адреса\n```\n\n### Linux Bash\n\n```bash\npwd && ls -la\nchmod 755 script.sh        # rwxr-xr-x\nps aux                     # Все процессы\ntop                        # Монитор ресурсов\nkill -9 PID\n```", 0, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9673), 25, 1, 11, "Основы операционных систем", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9673) },
                    { 18, "## Компьютерные сети\n\n### Модель OSI\n\n| Уровень | Название | Протоколы |\n|---------|----------|-----------|\n| 7 | Прикладной | HTTP, HTTPS, FTP, DNS |\n| 4 | Транспортный | TCP, UDP |\n| 3 | Сетевой | IP, ICMP |\n| 2 | Канальный | Ethernet, Wi-Fi |\n| 1 | Физический | Кабели, оптоволокно |\n\n### TCP vs UDP\n\n| | TCP | UDP |\n|--|-----|-----|\n| Надёжность | Гарантированная | Без гарантий |\n| Применение | HTTP, FTP | DNS, видео |\n\n### Основные порты\n\n| Порт | Сервис |\n|------|--------|\n| 22 | SSH |\n| 80 | HTTP |\n| 443 | HTTPS |\n| 3306 | MySQL |\n| 5432 | PostgreSQL |\n| 1433 | SQL Server |", 0, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9674), 30, 1, 12, "Модель OSI и стек TCP/IP", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9674) },
                    { 19, "## Git — Distributed Version Control System\n\n### Базовые команды\n\n```bash\ngit init\ngit clone https://github.com/...\ngit status && git diff\ngit add . && git commit -m \"feat: add login\"\n\n# Ветки\ngit branch feature/login\ngit checkout -b hotfix/bug-42\ngit merge feature/login\n\n# Удалённый репозиторий\ngit push origin main\ngit pull origin main\n```\n\n### Git Flow\n\n```\nmain    ●────────────────────────● (релиз)\n         \\\n develop  ●───●───●───────●───●\n                   \\     /\nfeature             ●───●\n```\n\n### .gitignore для .NET\n\n```gitignore\nbin/\nobj/\n*.user\n.vs/\nappsettings.Development.json\n.env\n```", 0, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9675), 30, 1, 13, "Git: система контроля версий", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9675) },
                    { 20, "## Тестирование ПО\n\n### Пирамида тестирования\n\n```\n      /\\ E2E — медленные\n     /──\\\n    / Intg\\\n   /──────\\\n  / Unit   \\ — быстрые, дешёвые\n /──────────\\\n```\n\n### xUnit\n\n```csharp\npublic class BankAccountTests\n{\n    [Fact]\n    public void Deposit_Positive_IncreasesBalance()\n    {\n        var acc = new BankAccount(\"Test\", 100m);\n        acc.Deposit(50m);\n        Assert.Equal(150m, acc.GetBalance());\n    }\n\n    [Theory]\n    [InlineData(0)]\n    [InlineData(-100)]\n    public void Deposit_NonPositive_Throws(decimal amount)\n    {\n        var acc = new BankAccount(\"Test\", 100m);\n        Assert.Throws<ArgumentException>(() => acc.Deposit(amount));\n    }\n}\n```\n\n### Moq\n\n```csharp\nvar mockRepo = new Mock<IOrderRepository>();\nmockRepo.Setup(r => r.SaveAsync(It.IsAny<Order>())).ReturnsAsync(42);\nvar service = new OrderService(mockRepo.Object);\nint id = await service.PlaceOrderAsync(new Order { Amount = 100 });\nAssert.Equal(42, id);\nmockRepo.Verify(r => r.SaveAsync(It.IsAny<Order>()), Times.Once);\n```", 0, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9676), 35, 1, 14, "Тестирование ПО: unit-тесты на xUnit", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9676) },
                    { 21, "## Docker\n\n### Dockerfile для .NET\n\n```dockerfile\nFROM mcr.microsoft.com/dotnet/sdk:8.0 AS build\nWORKDIR /src\nCOPY *.csproj .\nRUN dotnet restore\nCOPY . .\nRUN dotnet publish -c Release -o /app/publish\n\nFROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime\nWORKDIR /app\nCOPY --from=build /app/publish .\nEXPOSE 8080\nENTRYPOINT [\"dotnet\", \"MyApp.dll\"]\n```\n\n### Основные команды\n\n```bash\ndocker build -t myapp:1.0 .\ndocker run -p 8080:8080 myapp:1.0\ndocker ps && docker logs <id>\ndocker stop <id> && docker rm <id>\n```\n\n### Docker Compose\n\n```yaml\nservices:\n  api:\n    build: .\n    ports: [\"8080:8080\"]\n    depends_on: [db]\n  db:\n    image: mcr.microsoft.com/mssql/server:2022-latest\n    environment:\n      SA_PASSWORD: \"StrongP@ssw0rd\"\n      ACCEPT_EULA: \"Y\"\n```\n\n```bash\ndocker compose up -d\ndocker compose down\n```", 0, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9677), 35, 1, 15, "Docker: контейнеризация приложений", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9677) }
                });

            migrationBuilder.InsertData(
                table: "Questions",
                columns: new[] { "Id", "CreatedAt", "Explanation", "Points", "Text", "TopicId", "Type", "UpdatedAt" },
                values: new object[,]
                {
                    { 1, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9740), "Дискретность — алгоритм состоит из отдельных шагов.", 1, "Какое свойство алгоритма означает, что он разбит на отдельные шаги?", 1, 0, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9740) },
                    { 2, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9745), "Словесный, псевдокод, блок-схема и язык программирования — стандартные способы.", 2, "Выберите все корректные способы записи алгоритмов:", 1, 1, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9746) },
                    { 3, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9747), "Конечность — алгоритм обязательно должен завершиться.", 1, "Свойство алгоритма, означающее завершение за конечное число шагов — это:", 1, 0, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9747) },
                    { 4, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9748), "long (System.Int64) занимает 8 байт.", 1, "Какой тип занимает 8 байт и хранит большие целые числа в C#?", 2, 0, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9748) },
                    { 5, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9749), "decimal имеет 28-29 значащих цифр и предназначен для денег.", 1, "Какой тип использовать для точных финансовых вычислений в C#?", 2, 0, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9749) },
                    { 6, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9750), "int, bool, double и char — значимые типы, хранящиеся в стеке.", 2, "Какие из типов являются значимыми (value types) в C#?", 2, 1, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9750) },
                    { 7, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9751), "HashSet<T> хранит только уникальные элементы и O(1) для Contains.", 1, "Какая коллекция обеспечивает уникальность элементов и быстрое Contains?", 3, 0, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9751) },
                    { 8, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9752), "FirstOrDefault возвращает default если ничего не найдено.", 1, "Метод LINQ, возвращающий первый элемент или null если не найден:", 3, 0, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9752) },
                    { 9, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9753), "Инкапсуляция — скрытие внутреннего состояния объекта.", 1, "Принцип ООП — сокрытие деталей реализации — это:", 4, 0, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9753) },
                    { 10, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9754), "public, private, protected, internal — основные модификаторы.", 2, "Какие модификаторы доступа существуют в C#?", 4, 1, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9754) },
                    { 11, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9755), "sealed запрещает дальнейшее переопределение.", 1, "Ключевое слово для запрета переопределения метода в наследнике:", 5, 0, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9755) },
                    { 12, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9756), "finally выполняется вне зависимости от исключений.", 1, "Блок кода, выполняющийся всегда — даже при исключении:", 6, 0, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9757) },
                    { 13, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9757), "IndexOutOfRangeException — при обращении к несуществующему индексу.", 1, "Исключение при выходе за пределы массива в C#:", 6, 0, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9758) },
                    { 14, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9759), "async Task — правильный тип; async void нельзя await-нуть.", 1, "Правильный тип возврата async-метода без результата:", 7, 0, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9759) },
                    { 15, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9760), "Task.WhenAll ожидает завершения ВСЕХ задач параллельно.", 1, "Task.WhenAll запускает задачи:", 7, 0, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9760) },
                    { 16, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9761), "Dependency Inversion — зависимость от абстракций, не от реализаций.", 1, "Принцип D в SOLID означает:", 8, 0, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9761) },
                    { 17, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9762), "Single Responsibility, Open/Closed, Liskov, Interface Segregation, Dependency Inversion.", 2, "Какие принципы входят в SOLID?", 8, 1, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9762) },
                    { 18, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9763), "FK — атрибут, ссылающийся на PK другой таблицы.", 1, "Что такое внешний ключ (Foreign Key)?", 10, 0, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9763) },
                    { 19, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9764), "3НФ устраняет транзитивные зависимости между не-ключевыми атрибутами.", 1, "3НФ (третья нормальная форма) требует отсутствия:", 10, 0, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9764) },
                    { 20, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9765), "TRUNCATE удаляет все строки, но не саму таблицу.", 1, "Команда SQL для удаления данных, сохраняя структуру таблицы:", 11, 0, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9765) },
                    { 21, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9767), "Индекс ускоряет операции SELECT по индексированным столбцам.", 1, "Что создают для ускорения поиска по столбцу?", 11, 0, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9767) },
                    { 22, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9768), "LEFT JOIN возвращает все строки левой таблицы и совпадающие из правой.", 1, "JOIN, возвращающий все строки из левой таблицы:", 12, 0, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9768) },
                    { 23, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9769), "COUNT, SUM, AVG, MAX, MIN — стандартные агрегатные функции.", 2, "Какие из следующих являются агрегатными функциями SQL?", 12, 1, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9769) },
                    { 24, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9770), "AsNoTracking отключает отслеживание изменений — ускоряет запросы на чтение.", 1, "AsNoTracking() в EF Core означает:", 13, 0, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9771) },
                    { 25, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9771), "dotnet ef database update применяет ещё не применённые миграции.", 1, "Команда для применения миграции к базе данных:", 13, 0, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9772) },
                    { 26, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9772), "git checkout -b создаёт ветку и сразу переключается.", 1, "Команда Git для создания ветки и немедленного переключения на неё:", 19, 0, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9773) },
                    { 27, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9774), "bin/, obj/, .vs/ и секретные файлы не нужны в репозитории.", 2, "Что обычно добавляют в .gitignore в .NET-проекте?", 19, 1, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9774) },
                    { 28, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9775), "[Theory] с [InlineData] запускает тест с разными значениями.", 1, "Атрибут xUnit для параметризованных тестов с несколькими наборами данных:", 20, 0, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9775) },
                    { 29, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9776), "Подготовить данные, выполнить действие, проверить результат.", 1, "Паттерн AAA в тестировании: Arrange — Act — Assert означает:", 20, 0, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9776) },
                    { 30, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9777), "Image — неизменяемый шаблон контейнера, из которого запускают контейнеры.", 1, "Что такое Docker Image?", 21, 0, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9777) }
                });

            migrationBuilder.InsertData(
                table: "Answers",
                columns: new[] { "Id", "CreatedAt", "IsCorrect", "QuestionId", "Text", "UpdatedAt" },
                values: new object[,]
                {
                    { 1, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9801), true, 1, "Дискретность", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9801) },
                    { 2, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9805), false, 1, "Конечность", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9805) },
                    { 3, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9806), false, 1, "Определённость", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9806) },
                    { 4, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9806), false, 1, "Массовость", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9807) },
                    { 5, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9807), true, 2, "Словесный", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9808) },
                    { 6, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9808), true, 2, "Блок-схема", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9808) },
                    { 7, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9809), false, 2, "Таблица Excel", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9809) },
                    { 8, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9810), true, 2, "Псевдокод", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9810) },
                    { 9, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9811), true, 3, "Конечность", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9811) },
                    { 10, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9811), false, 3, "Результативность", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9812) },
                    { 11, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9812), false, 3, "Массовость", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9812) },
                    { 12, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9813), false, 3, "Дискретность", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9813) },
                    { 13, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9814), false, 4, "int", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9814) },
                    { 14, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9815), true, 4, "long", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9815) },
                    { 15, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9815), false, 4, "float", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9816) },
                    { 16, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9816), false, 4, "double", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9816) },
                    { 17, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9817), false, 5, "double", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9817) },
                    { 18, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9818), false, 5, "float", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9818) },
                    { 19, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9819), true, 5, "decimal", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9819) },
                    { 20, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9819), false, 5, "long", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9820) },
                    { 21, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9820), true, 6, "int", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9821) },
                    { 22, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9821), false, 6, "string", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9821) },
                    { 23, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9822), true, 6, "bool", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9822) },
                    { 24, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9823), true, 6, "double", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9823) },
                    { 25, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9824), false, 6, "object", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9824) },
                    { 26, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9824), false, 7, "List<T>", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9825) },
                    { 27, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9825), true, 7, "HashSet<T>", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9825) },
                    { 28, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9826), false, 7, "Queue<T>", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9826) },
                    { 29, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9827), false, 7, "Stack<T>", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9827) },
                    { 30, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9828), false, 8, "First()", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9828) },
                    { 31, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9828), true, 8, "FirstOrDefault()", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9829) },
                    { 32, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9829), false, 8, "Single()", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9829) },
                    { 33, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9830), false, 8, "Find()", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9830) },
                    { 34, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9831), false, 9, "Наследование", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9831) },
                    { 35, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9832), false, 9, "Полиморфизм", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9832) },
                    { 36, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9849), true, 9, "Инкапсуляция", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9850) },
                    { 37, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9850), false, 9, "Абстракция", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9851) },
                    { 38, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9851), true, 10, "public", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9851) },
                    { 39, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9852), true, 10, "private", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9852) },
                    { 40, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9853), false, 10, "hidden", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9853) },
                    { 41, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9854), true, 10, "protected", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9854) },
                    { 42, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9854), true, 10, "internal", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9855) },
                    { 43, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9855), false, 11, "abstract", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9855) },
                    { 44, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9856), true, 11, "sealed", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9856) },
                    { 45, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9857), false, 11, "static", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9857) },
                    { 46, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9857), false, 11, "readonly", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9858) },
                    { 47, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9858), false, 12, "try", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9859) },
                    { 48, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9859), false, 12, "catch", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9859) },
                    { 49, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9860), true, 12, "finally", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9860) },
                    { 50, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9861), false, 12, "when", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9861) },
                    { 51, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9861), false, 13, "NullReferenceException", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9862) },
                    { 52, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9862), true, 13, "IndexOutOfRangeException", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9863) },
                    { 53, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9863), false, 13, "InvalidOperationException", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9863) },
                    { 54, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9864), false, 13, "ArgumentOutOfRangeException", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9864) },
                    { 55, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9865), false, 14, "async void", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9865) },
                    { 56, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9865), true, 14, "async Task", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9866) },
                    { 57, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9866), false, 14, "Task<void>", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9867) },
                    { 58, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9867), false, 14, "void", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9867) },
                    { 59, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9868), false, 15, "Последовательно одну за другой", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9868) },
                    { 60, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9869), true, 15, "Параллельно, ждёт все", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9869) },
                    { 61, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9870), false, 15, "Только первую завершённую", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9870) },
                    { 62, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9870), false, 15, "Случайную из набора", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9871) },
                    { 63, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9871), false, 16, "Single Responsibility", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9871) },
                    { 64, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9872), false, 16, "Interface Segregation", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9872) },
                    { 65, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9873), true, 16, "Dependency Inversion", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9873) },
                    { 66, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9874), false, 16, "Open/Closed", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9874) },
                    { 67, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9874), true, 17, "Single Responsibility", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9875) },
                    { 68, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9875), true, 17, "Open/Closed", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9875) },
                    { 69, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9876), true, 17, "Liskov Substitution", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9876) },
                    { 70, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9877), false, 17, "Data Encapsulation", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9877) },
                    { 71, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9878), true, 17, "Dependency Inversion", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9878) },
                    { 72, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9878), false, 18, "Уникальный идентификатор строки", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9879) },
                    { 73, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9879), true, 18, "Ссылка на первичный ключ другой таблицы", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9879) },
                    { 74, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9880), false, 18, "Индекс для ускорения поиска", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9880) },
                    { 75, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9881), false, 18, "Ограничение уникальности значений столбца", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9881) },
                    { 76, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9882), false, 19, "Повторяющихся групп", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9882) },
                    { 77, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9882), false, 19, "Частичных зависимостей", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9883) },
                    { 78, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9883), true, 19, "Транзитивных зависимостей", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9883) },
                    { 79, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9884), false, 19, "Многозначных зависимостей", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9884) },
                    { 80, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9885), false, 20, "DROP", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9885) },
                    { 81, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9886), false, 20, "DELETE FROM ... WHERE 1=1", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9886) },
                    { 82, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9886), true, 20, "TRUNCATE", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9887) },
                    { 83, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9887), false, 20, "REMOVE", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9887) },
                    { 84, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9888), false, 21, "CONSTRAINT", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9888) },
                    { 85, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9889), true, 21, "INDEX", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9889) },
                    { 86, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9890), false, 21, "TRIGGER", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9890) },
                    { 87, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9890), false, 21, "VIEW", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9891) },
                    { 88, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9891), false, 22, "INNER JOIN", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9891) },
                    { 89, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9892), true, 22, "LEFT JOIN", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9892) },
                    { 90, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9893), false, 22, "FULL OUTER JOIN", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9893) },
                    { 91, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9894), false, 22, "CROSS JOIN", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9894) },
                    { 92, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9894), true, 23, "COUNT", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9895) },
                    { 93, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9895), true, 23, "SUM", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9895) },
                    { 94, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9896), false, 23, "CONCAT", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9896) },
                    { 95, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9897), true, 23, "AVG", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9897) },
                    { 96, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9898), false, 23, "UPPER", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9898) },
                    { 97, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9898), false, 24, "Отключает ленивую загрузку", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9899) },
                    { 98, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9899), true, 24, "Отключает отслеживание изменений сущностей", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9899) },
                    { 99, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9900), false, 24, "Запрещает операции записи", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9900) },
                    { 100, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9901), false, 24, "Возвращает данные без JOIN", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9901) },
                    { 101, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9902), false, 25, "dotnet ef migrations add", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9902) },
                    { 102, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9902), true, 25, "dotnet ef database update", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9903) },
                    { 103, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9903), false, 25, "dotnet ef migrations remove", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9903) },
                    { 104, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9904), false, 25, "dotnet build", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9904) },
                    { 105, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9905), false, 26, "git branch && git switch", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9905) },
                    { 106, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9906), true, 26, "git checkout -b", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9906) },
                    { 107, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9906), false, 26, "git new branch", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9907) },
                    { 108, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9907), false, 26, "git create -b", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9907) },
                    { 109, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9908), true, 27, "bin/", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9908) },
                    { 110, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9909), true, 27, "obj/", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9909) },
                    { 111, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9910), false, 27, "src/", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9910) },
                    { 112, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9910), true, 27, ".env", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9911) },
                    { 113, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9911), false, 27, "README.md", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9911) },
                    { 114, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9912), false, 28, "[Fact]", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9912) },
                    { 115, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9913), true, 28, "[Theory]", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9913) },
                    { 116, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9914), false, 28, "[Test]", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9914) },
                    { 117, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9914), false, 28, "[DataTest]", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9915) },
                    { 118, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9915), false, 29, "Выполни, проверь, задокументируй", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9915) },
                    { 119, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9916), true, 29, "Подготовь данные, выполни действие, проверь результат", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9916) },
                    { 120, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9917), false, 29, "Авторизуй, аутентифицируй, авторизуй снова", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9917) },
                    { 121, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9918), false, 29, "Создай, прочитай, обнови", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9918) },
                    { 122, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9918), false, 30, "Запущенный экземпляр контейнера", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9919) },
                    { 123, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9919), true, 30, "Неизменяемый шаблон для создания контейнеров", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9919) },
                    { 124, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9920), false, 30, "Файл конфигурации Docker Compose", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9920) },
                    { 125, new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9921), false, 30, "Хранилище образов (Docker Hub)", new DateTime(2026, 4, 14, 22, 33, 18, 395, DateTimeKind.Utc).AddTicks(9921) }
                });

            migrationBuilder.CreateIndex(
                name: "IX_AiCache_PromptHash",
                table: "AiCache",
                column: "PromptHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Answers_QuestionId",
                table: "Answers",
                column: "QuestionId");

            migrationBuilder.CreateIndex(
                name: "IX_Questions_TopicId",
                table: "Questions",
                column: "TopicId");

            migrationBuilder.CreateIndex(
                name: "IX_Sections_ModuleId",
                table: "Sections",
                column: "ModuleId");

            migrationBuilder.CreateIndex(
                name: "IX_TestResults_TopicId",
                table: "TestResults",
                column: "TopicId");

            migrationBuilder.CreateIndex(
                name: "IX_TestResults_UserId",
                table: "TestResults",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Topics_SectionId",
                table: "Topics",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_UserAnswers_QuestionId",
                table: "UserAnswers",
                column: "QuestionId");

            migrationBuilder.CreateIndex(
                name: "IX_UserAnswers_TestResultId",
                table: "UserAnswers",
                column: "TestResultId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AiCache");

            migrationBuilder.DropTable(
                name: "Answers");

            migrationBuilder.DropTable(
                name: "UserAnswers");

            migrationBuilder.DropTable(
                name: "Questions");

            migrationBuilder.DropTable(
                name: "TestResults");

            migrationBuilder.DropTable(
                name: "Topics");

            migrationBuilder.DropTable(
                name: "Users");

            migrationBuilder.DropTable(
                name: "Sections");

            migrationBuilder.DropTable(
                name: "Modules");
        }
    }
}
