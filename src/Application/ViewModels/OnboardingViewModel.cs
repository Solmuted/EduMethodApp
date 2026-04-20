// ─── OnboardingViewModel.cs ───────────────────────────────────────────────────
// Файл: src/Application/ViewModels/OnboardingViewModel.cs
//
// Вся логика онбординга вынесена из OnboardingWindow.xaml.cs в ViewModel:
// навигация по шагам, валидация, сбор результатов.
// OnboardingWindow отвечает только за UI (построение дерева контролов).

using System.Collections.ObjectModel;
using EduMethodApp.Core.Models;

namespace EduMethodApp.Application.ViewModels;

// ── Вспомогательная модель одного модуля для выбора ──────────────────────────

public class ModuleSelectionItem : BaseViewModel
{
    public int    Id    { get; }
    public string Title { get; }

    private bool _isSelected = true;
    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }

    public ModuleSelectionItem(Module module)
    {
        Id    = module.Id;
        Title = module.Title;
    }
}

// ── ViewModel ─────────────────────────────────────────────────────────────────

public class OnboardingViewModel : BaseViewModel
{
    private const int TotalSteps = 3;

    // ── Результаты онбординга (читаются снаружи после Close) ─────────────────
    public bool         Completed         { get; private set; }
    public string       UserName          { get; private set; } = "";
    public List<int>    SelectedModuleIds { get; private set; } = new();
    public string?      GroqApiKey        { get; private set; }

    // ── Шаги ─────────────────────────────────────────────────────────────────
    private int _currentStep = 1;
    public int CurrentStep
    {
        get => _currentStep;
        private set
        {
            if (SetProperty(ref _currentStep, value))
            {
                OnPropertyChanged(nameof(CanGoBack));
                OnPropertyChanged(nameof(IsLastStep));
                OnPropertyChanged(nameof(NextButtonLabel));
                OnPropertyChanged(nameof(IsStep1));
                OnPropertyChanged(nameof(IsStep2));
                OnPropertyChanged(nameof(IsStep3));
                UpdateStepIndicators();
            }
        }
    }

    public bool CanGoBack    => CurrentStep > 1;
    public bool IsLastStep   => CurrentStep == TotalSteps;
    public string NextButtonLabel => IsLastStep ? "✓  Начать!" : "Далее →";

    public bool IsStep1 => CurrentStep == 1;
    public bool IsStep2 => CurrentStep == 2;
    public bool IsStep3 => CurrentStep == 3;

    // ── Шаг 1: имя ───────────────────────────────────────────────────────────
    private string _nameInput = "";
    public string NameInput
    {
        get => _nameInput;
        set
        {
            SetProperty(ref _nameInput, value);
            NameError = "";
        }
    }

    private string _nameError = "";
    public string NameError
    {
        get => _nameError;
        private set => SetProperty(ref _nameError, value);
    }

    // ── Шаг 2: модули ────────────────────────────────────────────────────────
    public ObservableCollection<ModuleSelectionItem> Modules { get; } = new();

    private string _moduleError = "";
    public string ModuleError
    {
        get => _moduleError;
        private set => SetProperty(ref _moduleError, value);
    }

    // ── Шаг 3: API-ключ ──────────────────────────────────────────────────────
    // PasswordBox не поддерживает двустороннее Binding — значение передаётся
    // через SetApiKey(), которую вызывает View при попытке перейти вперёд.
    private string _apiKeyInput = "";
    public void SetApiKey(string value) => _apiKeyInput = value;

    // ── Индикаторы шагов ─────────────────────────────────────────────────────
    public ObservableCollection<StepIndicatorVm> StepIndicators { get; } = new();

    // ─── Команды ──────────────────────────────────────────────────────────────

    public RelayCommand BackCommand  { get; }
    public RelayCommand NextCommand  { get; }
    public RelayCommand CloseCommand { get; }

    // Событие: ViewModel просит Window закрыться
    public event Action? CloseRequested;

    // ─── Конструктор ──────────────────────────────────────────────────────────

    public OnboardingViewModel(IEnumerable<Module> modules)
    {
        foreach (var m in modules)
            Modules.Add(new ModuleSelectionItem(m));

        for (int i = 1; i <= TotalSteps; i++)
            StepIndicators.Add(new StepIndicatorVm(i, new[] { "Ваше имя", "Модули", "API Groq" }[i - 1]));

        BackCommand  = new RelayCommand(_ => GoBack(), _ => CanGoBack);
        NextCommand  = new RelayCommand(_ => TryAdvance());
        CloseCommand = new RelayCommand(_ => { Completed = false; CloseRequested?.Invoke(); });

        UpdateStepIndicators();
    }

    // ─── Навигация ────────────────────────────────────────────────────────────

    private void GoBack()
    {
        if (CurrentStep > 1)
            CurrentStep--;
    }

    public void TryAdvance()
    {
        if (!ValidateCurrentStep()) return;

        if (CurrentStep == TotalSteps)
        {
            Finish();
            return;
        }

        CurrentStep++;
    }

    private bool ValidateCurrentStep()
    {
        if (CurrentStep == 1)
        {
            if (string.IsNullOrWhiteSpace(NameInput))
            {
                NameError = "⚠  Пожалуйста, введите имя";
                return false;
            }
            NameError = "";
        }

        if (CurrentStep == 2)
        {
            if (!Modules.Any(m => m.IsSelected))
            {
                ModuleError = "⚠  Выберите хотя бы один модуль";
                return false;
            }
            ModuleError = "";
        }

        return true;
    }

    private void Finish()
    {
        UserName          = NameInput.Trim();
        SelectedModuleIds = Modules.Where(m => m.IsSelected).Select(m => m.Id).ToList();
        GroqApiKey        = string.IsNullOrWhiteSpace(_apiKeyInput) ? null : _apiKeyInput;
        Completed         = true;
        CloseRequested?.Invoke();
    }

    // ─── Индикаторы ───────────────────────────────────────────────────────────

    private void UpdateStepIndicators()
    {
        for (int i = 0; i < StepIndicators.Count; i++)
            StepIndicators[i].Update(i + 1, CurrentStep);
    }
}

// ── Вспомогательная VM одного индикатора шага ─────────────────────────────────

public class StepIndicatorVm : BaseViewModel
{
    public int    StepNumber { get; }
    public string Label      { get; }

    private bool _isCompleted;
    public bool IsCompleted
    {
        get => _isCompleted;
        private set => SetProperty(ref _isCompleted, value);
    }

    private bool _isActive;
    public bool IsActive
    {
        get => _isActive;
        private set => SetProperty(ref _isActive, value);
    }

    // Текст внутри кружка: "✓" если завершён, иначе номер
    public string DotText => IsCompleted ? "✓" : StepNumber.ToString();

    public StepIndicatorVm(int stepNumber, string label)
    {
        StepNumber = stepNumber;
        Label      = label;
    }

    public void Update(int stepNumber, int currentStep)
    {
        IsCompleted = stepNumber < currentStep;
        IsActive    = stepNumber == currentStep;
        OnPropertyChanged(nameof(DotText));
    }
}
