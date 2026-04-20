using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace EduMethodApp.Application.ViewModels;

// ─── Base ViewModel ───────────────────────────────────────────────────────────

public abstract class BaseViewModel : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    // ── Глобальный обработчик ошибок ──────────────────────────────────────────
    /// <summary>
    /// Срабатывает каждый раз, когда RunSafeAsync перехватывает исключение.
    /// MainWindow подписывается на это событие и показывает снэкбар-уведомление.
    /// </summary>
    public static event EventHandler<ErrorOccurredEventArgs>? ErrorOccurred;

    /// <summary>Вызвать из UI-слоя для показа глобального сообщения об ошибке.</summary>
    protected static void RaiseError(string message, Exception? ex = null)
        => ErrorOccurred?.Invoke(null, new ErrorOccurredEventArgs(message, ex));

    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        return true;
    }

    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    private bool _isBusy;
    public bool IsBusy
    {
        get => _isBusy;
        set => SetProperty(ref _isBusy, value);
    }

    private string? _errorMessage;
    public string? ErrorMessage
    {
        get => _errorMessage;
        set
        {
            SetProperty(ref _errorMessage, value);
            OnPropertyChanged(nameof(HasError));
        }
    }

    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

    protected async Task RunSafeAsync(Func<Task> action, string? loadingMessage = null)
    {
        IsBusy = true;
        ErrorMessage = null;
        try { await action(); }
        catch (OperationCanceledException) { /* ignore */ }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            RaiseError(ex.Message, ex);
            System.Diagnostics.Debug.WriteLine($"[RunSafeAsync ERROR] {ex.GetType().Name}: {ex.Message} | {ex.StackTrace}");
        }
        finally { IsBusy = false; }
    }
}

// ─── ErrorOccurredEventArgs ───────────────────────────────────────────────────

public sealed class ErrorOccurredEventArgs : EventArgs
{
    public string Message { get; }
    public Exception? Exception { get; }

    public ErrorOccurredEventArgs(string message, Exception? exception = null)
    {
        Message   = message;
        Exception = exception;
    }
}

// ─── IAsyncCommand ────────────────────────────────────────────────────────────

public interface IAsyncCommand : ICommand
{
    void RaiseCanExecuteChanged();
    Task ExecuteAsync(object? parameter);
}

// ─── RelayCommand ─────────────────────────────────────────────────────────────

public class RelayCommand : ICommand
{
    private readonly Action<object?> _execute;
    private readonly Func<object?, bool>? _canExecute;

    public RelayCommand(Action<object?> execute, Func<object?, bool>? canExecute = null)
    {
        _execute = execute;
        _canExecute = canExecute;
    }

    public RelayCommand(Action execute, Func<bool>? canExecute = null)
        : this(_ => execute(), canExecute is null ? null : _ => canExecute()) { }

    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    public bool CanExecute(object? parameter) => _canExecute?.Invoke(parameter) ?? true;
    public void Execute(object? parameter) => _execute(parameter);
    public void RaiseCanExecuteChanged() => CommandManager.InvalidateRequerySuggested();
}

// ─── AsyncRelayCommand ────────────────────────────────────────────────────────

public class AsyncRelayCommand : IAsyncCommand
{
    private readonly Func<object?, CancellationToken, Task> _execute;
    private readonly Func<object?, bool>? _canExecute;
    private CancellationTokenSource? _cts;
    private bool _isExecuting;

    public AsyncRelayCommand(Func<Task> execute, Func<bool>? canExecute = null)
        : this((_, ct) => execute(), canExecute is null ? null : _ => canExecute()) { }

    public AsyncRelayCommand(Func<object?, CancellationToken, Task> execute, Func<object?, bool>? canExecute = null)
    {
        _execute = execute;
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    public bool CanExecute(object? parameter) => !_isExecuting && (_canExecute?.Invoke(parameter) ?? true);

    public async void Execute(object? parameter)
    {
        if (_isExecuting) return;
        _cts?.Cancel();
        _cts = new CancellationTokenSource();
        _isExecuting = true;
        CommandManager.InvalidateRequerySuggested();
        try { await _execute(parameter, _cts.Token); }
        finally
        {
            _isExecuting = false;
            CommandManager.InvalidateRequerySuggested();
        }
    }

    public void RaiseCanExecuteChanged() => CommandManager.InvalidateRequerySuggested();
    public void Cancel() => _cts?.Cancel();

    public async Task ExecuteAsync(object? parameter)
    {
        if (_isExecuting) return;
        _cts?.Cancel();
        _cts = new CancellationTokenSource();
        _isExecuting = true;
        CommandManager.InvalidateRequerySuggested();
        try { await _execute(parameter, _cts.Token); }
        finally
        {
            _isExecuting = false;
            CommandManager.InvalidateRequerySuggested();
        }
    }
}

// ─── RelayCommand<T> ──────────────────────────────────────────────────────────

public class RelayCommand<T> : ICommand
{
    private readonly Action<T?> _exec;
    private readonly Func<T?, bool>? _can;

    public RelayCommand(Action<T?> exec, Func<T?, bool>? can = null)
    {
        _exec = exec;
        _can = can;
    }

    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    public bool CanExecute(object? p) => _can?.Invoke(p is T t ? t : default) ?? true;
    public void Execute(object? p)
    {
#if DEBUG
        if (p is not null && p is not T)
            throw new ArgumentException(
                $"RelayCommand<{typeof(T).Name}> received parameter of type '{p.GetType().Name}'.");
#endif
        _exec(p is T val ? val : default);
    }
}

// ─── DebounceHelper ───────────────────────────────────────────────────────────
/// <summary>
/// Единый хелпер для debounce-логики.
/// Использование:
///   private readonly DebounceHelper _debounce = new(delayMs: 300);
///   _debounce.Schedule(() => ApplyFilters());
/// </summary>
public sealed class DebounceHelper : IDisposable
{
    private readonly int _delayMs;
    private System.Threading.Timer? _timer;

    public DebounceHelper(int delayMs = 300) => _delayMs = delayMs;

    /// <summary>
    /// Запускает <paramref name="action"/> через <see cref="_delayMs"/> мс,
    /// отменяя предыдущий отложенный вызов если он ещё не выполнился.
    /// Action выполняется в потоке пула — используй ScheduleOnUi если нужно обновить UI.
    /// </summary>
    public void Schedule(Action action)
    {
        _timer?.Dispose();
        _timer = new System.Threading.Timer(
            _ => action(),
            state: null,
            dueTime: _delayMs,
            period: System.Threading.Timeout.Infinite);
    }

    /// <summary>
    /// Запускает <paramref name="action"/> в UI-потоке через Dispatcher.
    /// </summary>
    public void ScheduleOnUi(Action action, System.Windows.Threading.Dispatcher dispatcher)
        => Schedule(() => dispatcher.Invoke(action));

    public void Dispose() => _timer?.Dispose();
}
