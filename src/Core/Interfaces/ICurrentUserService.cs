namespace EduMethodApp.Core.Interfaces;

/// <summary>
/// Предоставляет идентификатор и имя текущего пользователя.
/// Поддерживает переключение профиля через событие UserChanged.
/// </summary>
public interface ICurrentUserService
{
    int    CurrentUserId   { get; }
    string CurrentUserName { get; }

    /// <summary>Вызывается после смены активного профиля.</summary>
    event EventHandler<UserChangedEventArgs> UserChanged;

    void SwitchUser(int userId, string name);
}

public sealed class UserChangedEventArgs : EventArgs
{
    public int    UserId { get; }
    public string Name   { get; }
    public UserChangedEventArgs(int userId, string name) { UserId = userId; Name = name; }
}
