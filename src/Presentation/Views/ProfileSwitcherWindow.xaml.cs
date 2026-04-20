using System.Windows;
using System.Windows.Controls;
using EduMethodApp.Application.Services;
using EduMethodApp.Application.ViewModels;
using EduMethodApp.Core.Interfaces;
using EduMethodApp.Core.Models;
using EduMethodApp.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EduMethodApp.Presentation.Views;

public partial class ProfileSwitcherWindow : Window
{
    private readonly IDbContextFactory<AppDbContext> _dbFactory;
    private readonly ICurrentUserService             _currentUser;
    private readonly INavigationService              _navigation;
    private List<User>                               _users = new();

    public ProfileSwitcherWindow(
        IDbContextFactory<AppDbContext> dbFactory,
        ICurrentUserService currentUser,
        INavigationService navigation)
    {
        _dbFactory   = dbFactory;
        _currentUser = currentUser;
        _navigation  = navigation;
        InitializeComponent();
        Loaded += async (_, _) => await LoadUsersAsync();
    }

    // ── Загрузка пользователей ────────────────────────────────────────────────

    private async Task LoadUsersAsync()
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        _users = await db.Users.OrderBy(u => u.Name).ToListAsync();
        UsersListBox.ItemsSource = _users;

        // Выделить текущего
        var current = _users.FirstOrDefault(u => u.Id == _currentUser.CurrentUserId);
        if (current is not null)
            UsersListBox.SelectedItem = current;
    }

    // ── Выбор профиля ────────────────────────────────────────────────────────

    private void SelectButton_Click(object sender, RoutedEventArgs e)
    {
        if (UsersListBox.SelectedItem is not User user) return;
        _currentUser.SwitchUser(user.Id, user.Name);
        _navigation.ClearHistory();
        Close();
    }

    // ── Создание нового профиля ──────────────────────────────────────────────

    private async void CreateButton_Click(object sender, RoutedEventArgs e)
    {
        var name  = NewNameBox.Text.Trim();
        var email = NewEmailBox.Text.Trim();

        if (string.IsNullOrEmpty(name))
        {
            MessageBox.Show("Введите имя пользователя.", "Ошибка",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        await using var db = await _dbFactory.CreateDbContextAsync();
        var user = new User
        {
            Name      = name,
            Email     = string.IsNullOrEmpty(email) ? $"{name.ToLower().Replace(" ", "")}@edu.local" : email,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();

        NewNameBox.Text  = string.Empty;
        NewEmailBox.Text = string.Empty;

        await LoadUsersAsync();

        // Автовыбор созданного профиля
        UsersListBox.SelectedItem = _users.FirstOrDefault(u => u.Id == user.Id);
    }

    // ── Удаление профиля ─────────────────────────────────────────────────────

    private async void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (UsersListBox.SelectedItem is not User user) return;

        if (user.Id == 1)
        {
            MessageBox.Show("Нельзя удалить профиль по умолчанию.", "Ошибка",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var confirm = MessageBox.Show(
            $"Удалить профиль «{user.Name}»?\nВсе данные (результаты тестов, прогресс) будут потеряны.",
            "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);

        if (confirm != MessageBoxResult.Yes) return;

        await using var db = await _dbFactory.CreateDbContextAsync();
        var dbUser = await db.Users.FindAsync(user.Id);
        if (dbUser is not null)
        {
            db.Users.Remove(dbUser);
            await db.SaveChangesAsync();
        }

        // Если удалили текущего — переключить на дефолтного
        if (_currentUser.CurrentUserId == user.Id)
            _currentUser.SwitchUser(1, "Студент");

        await LoadUsersAsync();
    }

    private void TitleBar_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.LeftButton == System.Windows.Input.MouseButtonState.Pressed)
            DragMove();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e) => Close();
}
