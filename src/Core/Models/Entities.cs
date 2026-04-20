using EduMethodApp.Core.Enums;

namespace EduMethodApp.Core.Models;

// ─── User ───────────────────────────────────────────────────────────────────

public class User : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    public ICollection<TestResult> TestResults { get; set; } = new List<TestResult>();
}

// ─── Module / Section / Topic ────────────────────────────────────────────────

/// <summary>Top-level professional module (ПМ).</summary>
public class Module : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string IconPath { get; set; } = string.Empty;
    public int OrderIndex { get; set; }

    public ICollection<Section> Sections  { get; set; } = new List<Section>();
    public ICollection<ModuleResource> Resources { get; set; } = new List<ModuleResource>();
}

/// <summary>
/// Тип прикреплённого ресурса модуля.
/// Определяет иконку и поведение кнопки (скачать файл или открыть ссылку).
/// </summary>
public enum ResourceType
{
    Excel = 0,
    Word  = 1,
    Pdf   = 2,
    Link  = 3,
}

/// <summary>
/// Файл или ссылка, прикреплённые к модулю (методичка, таблица, презентация и т.п.).
/// FilePath — путь к локальному файлу относительно папки приложения,
/// либо URL для ResourceType.Link.
/// </summary>
public class ModuleResource : BaseEntity
{
    public int ModuleId { get; set; }
    public Module Module { get; set; } = null!;

    /// <summary>Отображаемое название кнопки, напр. «Методичка», «Таблица оценок».</summary>
    public string Label { get; set; } = string.Empty;

    public ResourceType Type { get; set; } = ResourceType.Pdf;

    /// <summary>Относительный путь к файлу ИЛИ полный URL (для Type = Link).</summary>
    public string FilePath { get; set; } = string.Empty;
}

/// <summary>Section inside a module (Раздел).</summary>
public class Section : BaseEntity
{
    public int ModuleId { get; set; }
    public Module Module { get; set; } = null!;

    public string Title { get; set; } = string.Empty;
    public int OrderIndex { get; set; }

    public ICollection<Topic> Topics { get; set; } = new List<Topic>();
}

/// <summary>Topic with Markdown/HTML content.</summary>
public class Topic : BaseEntity
{
    public int SectionId { get; set; }
    public Section Section { get; set; } = null!;

    public string Title { get; set; } = string.Empty;
    /// <summary>Content stored as Markdown or HTML.</summary>
    public string Content { get; set; } = string.Empty;
    public ContentFormat ContentFormat { get; set; } = ContentFormat.Markdown;
    public int OrderIndex { get; set; }
    public int EstimatedMinutes { get; set; } = 10;

    public ICollection<Question> Questions { get; set; } = new List<Question>();
}

// ─── Questions ───────────────────────────────────────────────────────────────

public class Question : BaseEntity
{
    public int TopicId { get; set; }
    public Topic Topic { get; set; } = null!;

    public string Text { get; set; } = string.Empty;
    public QuestionType Type { get; set; } = QuestionType.SingleChoice;
    public string? Explanation { get; set; }
    public int Points { get; set; } = 1;

    public ICollection<Answer> Answers { get; set; } = new List<Answer>();
}

public class Answer : BaseEntity
{
    public int QuestionId { get; set; }
    public Question Question { get; set; } = null!;

    public string Text { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }
}

// ─── Test Results ─────────────────────────────────────────────────────────────

public class TestResult : BaseEntity
{
    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public int TopicId { get; set; }
    public Topic Topic { get; set; } = null!;

    public int Score { get; set; }
    public int MaxScore { get; set; }
    public int DurationSeconds { get; set; }
    public DateTime CompletedAt { get; set; } = DateTime.Now;

    public ICollection<UserAnswer> UserAnswers { get; set; } = new List<UserAnswer>();

    public double Percentage => MaxScore > 0 ? (double)Score / MaxScore * 100 : 0;
    public bool IsPassed => Percentage >= 60;
}

public class UserAnswer : BaseEntity
{
    public int TestResultId { get; set; }
    public TestResult TestResult { get; set; } = null!;

    public int QuestionId { get; set; }
    public Question Question { get; set; } = null!;

    public bool IsCorrect { get; set; }

    /// <summary>
    /// Нормализованная связь: выбранные варианты ответа хранятся
    /// в отдельной таблице UserAnswerSelection, а не в CSV-строке.
    /// </summary>
    public ICollection<UserAnswerSelection> Selections { get; set; } = new List<UserAnswerSelection>();

    // ── Обратная совместимость с UI-кодом ────────────────────────────────────
    // Вычисляемое свойство, которое собирает IDs из коллекции Selections.
    // Позволяет не менять логику в TestViewModel/SubmitAsync.
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public string SelectedAnswerIds
    {
        get => string.Join(",", Selections.Select(s => s.AnswerId));
        set
        {
            // setter используется только в тестах и при десериализации
            Selections = value
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(s => int.TryParse(s.Trim(), out var id) ? id : 0)
                .Where(id => id > 0)
                .Select(id => new UserAnswerSelection { AnswerId = id })
                .ToList();
        }
    }
}

/// <summary>
/// Нормализованная таблица выбранных ответов (вместо CSV-строки в UserAnswer).
/// Каждая запись = один выбранный вариант ответа для конкретного UserAnswer.
/// </summary>
public class UserAnswerSelection
{
    public int Id { get; set; }

    public int UserAnswerId { get; set; }
    public UserAnswer UserAnswer { get; set; } = null!;

    public int AnswerId { get; set; }
    public Answer Answer { get; set; } = null!;
}

// ─── Conspectus (Конспекты) ──────────────────────────────────────────────────

/// <summary>
/// Учебный конспект — методический материал, привязанный к модулю и теме.
/// Хранит счётчик скачиваний и метаданные для поиска/сортировки.
/// </summary>
public class Conspectus : BaseEntity
{
    public string Title       { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    /// <summary>Относительный путь к .docx-файлу (или URL).</summary>
    public string FilePath    { get; set; } = string.Empty;

    /// <summary>Иконка-эмодзи для визуального отличия карточек.</summary>
    public string IconEmoji   { get; set; } = "📄";

    public int ModuleId { get; set; }
    public Module Module { get; set; } = null!;

    /// <summary>Привязка к конкретной теме (опционально).</summary>
    public int? TopicId { get; set; }
    public Topic? Topic { get; set; }

    /// <summary>Счётчик скачиваний — инкрементируется при каждом скачивании.</summary>
    public int DownloadCount  { get; set; }
}

// ─── AI Cache ─────────────────────────────────────────────────────────────────

public class AiCacheEntry : BaseEntity
{
    public string PromptHash { get; set; } = string.Empty;
    public string Prompt { get; set; } = string.Empty;
    public string Response { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public bool IsExpired => DateTime.Now > ExpiresAt;
}
