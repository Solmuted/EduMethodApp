// Файл: src/Core/Models/FlashcardEntity.cs
// Добавьте этот класс в Entities.cs (или создайте отдельный файл)

namespace EduMethodApp.Core.Models;

/// <summary>
/// Флешкарта — карточка "вопрос / ответ" по теме.
/// Может быть сгенерирована AI или добавлена вручную преподавателем.
/// </summary>
public class Flashcard : BaseEntity
{
    public int TopicId { get; set; }
    public Topic Topic { get; set; } = null!;

    public string Question { get; set; } = string.Empty;
    public string Answer   { get; set; } = string.Empty;

    /// <summary>true — сгенерирована AI, false — создана вручную.</summary>
    public bool IsAiGenerated { get; set; } = true;

    public new DateTime CreatedAt { get; set; } = DateTime.Now;
}
