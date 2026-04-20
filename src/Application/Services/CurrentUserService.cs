using EduMethodApp.Core.Interfaces;

namespace EduMethodApp.Application.Services;

/// <summary>
/// Реализация с поддержкой переключения профиля.
/// По умолчанию — первый пользователь (Id=1, Студент).
/// </summary>
public sealed class CurrentUserService : ICurrentUserService
{
    private int    _userId = 1;
    private string _name   = "Студент";

    public int    CurrentUserId   => _userId;
    public string CurrentUserName => _name;

    public event EventHandler<UserChangedEventArgs>? UserChanged;

    public void SwitchUser(int userId, string name)
    {
        _userId = userId;
        _name   = name;
        UserChanged?.Invoke(this, new UserChangedEventArgs(userId, name));
    }
}
