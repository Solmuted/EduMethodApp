// Converters.cs (обновлённая версия)
// Файл: src/Presentation/Converters/Converters.cs
// Изменение: добавлен TabToStyleConverter для подсветки активной вкладки

using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using EduMethodApp.Core.Enums;

namespace EduMethodApp.Presentation.Converters;

// ─── Bool → Visibility ────────────────────────────────────────────────────────
// ─── Bool → Bool (Inverse) ────────────────────────────────────────────────────

[ValueConversion(typeof(bool), typeof(bool))]
public class InverseBoolConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
        => value is bool b ? !b : true;

    public object ConvertBack(object value, Type t, object p, CultureInfo c)
        => value is bool b ? !b : true;
}



[ValueConversion(typeof(bool), typeof(Visibility))]
public class BoolToVisibilityConverter : IValueConverter
{
    public bool Invert { get; set; }

    public object Convert(object value, Type t, object p, CultureInfo c)
    {
        var b = value is bool v && v;
        if (Invert) b = !b;
        return b ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type t, object p, CultureInfo c)
        => value is Visibility vis && vis == Visibility.Visible;
}

// ─── Null → Visibility ────────────────────────────────────────────────────────

[ValueConversion(typeof(object), typeof(Visibility))]
public class NullToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
        => value is null ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object v, Type t, object p, CultureInfo c) => Binding.DoNothing;
}

// ─── Null-or-empty string → Visibility ───────────────────────────────────────

public class NullOrEmptyToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
        => string.IsNullOrEmpty(value as string) ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object v, Type t, object p, CultureInfo c) => Binding.DoNothing;
}

// ─── Chat Role → Visibility ───────────────────────────────────────────────────

[ValueConversion(typeof(string), typeof(Visibility))]
public class RoleToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type t, object parameter, CultureInfo c)
    {
        var role     = value?.ToString() ?? "";
        var expected = parameter?.ToString() ?? "";
        return role.Equals(expected, StringComparison.OrdinalIgnoreCase)
            ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object v, Type t, object p, CultureInfo c) => Binding.DoNothing;
}

// ─── Seconds → "mm:ss" ───────────────────────────────────────────────────────

[ValueConversion(typeof(int), typeof(string))]
public class SecondsToTimeConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
    {
        var secs = value is int i ? i : 0;
        return $"{secs / 60:D2}:{secs % 60:D2}";
    }

    public object ConvertBack(object v, Type t, object p, CultureInfo c) => Binding.DoNothing;
}

// ─── QuestionType → Russian label ────────────────────────────────────────────

[ValueConversion(typeof(QuestionType), typeof(string))]
public class QuestionTypeConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
        => value is QuestionType qt
            ? qt == QuestionType.SingleChoice ? "Один правильный ответ" : "Несколько правильных ответов"
            : "";

    public object ConvertBack(object v, Type t, object p, CultureInfo c) => Binding.DoNothing;
}

// ─── IsPassed → Text ─────────────────────────────────────────────────────────

[ValueConversion(typeof(bool), typeof(string))]
public class PassedToTextConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
        => value is bool b && b ? "Зачтено ✓" : "Не зачтено ✗";

    public object ConvertBack(object v, Type t, object p, CultureInfo c) => Binding.DoNothing;
}

// ─── IsPassed → Emoji ────────────────────────────────────────────────────────

[ValueConversion(typeof(bool), typeof(string))]
public class PassedToEmojiConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
        => value is bool b && b ? "🎉" : "😔";

    public object ConvertBack(object v, Type t, object p, CultureInfo c) => Binding.DoNothing;
}

// ─── IsPassed → Background brush ─────────────────────────────────────────────

[ValueConversion(typeof(bool), typeof(Brush))]
public class PassedToBackgroundConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
        => value is bool b && b
            ? new SolidColorBrush(Color.FromRgb(240, 255, 244))
            : new SolidColorBrush(Color.FromRgb(255, 241, 242));

    public object ConvertBack(object v, Type t, object p, CultureInfo c) => Binding.DoNothing;
}

// ─── IsPassed → Foreground brush ─────────────────────────────────────────────

[ValueConversion(typeof(bool), typeof(Brush))]
public class PassedToForegroundConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
        => value is bool b && b
            ? new SolidColorBrush(Color.FromRgb(34, 197, 94))
            : new SolidColorBrush(Color.FromRgb(239, 68, 68));

    public object ConvertBack(object v, Type t, object p, CultureInfo c) => Binding.DoNothing;
}

// ─── IsCorrect → Emoji ───────────────────────────────────────────────────────

[ValueConversion(typeof(bool), typeof(string))]
public class CorrectToEmojiConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
        => value is bool b && b ? "✅" : "❌";

    public object ConvertBack(object v, Type t, object p, CultureInfo c) => Binding.DoNothing;
}

// ─── HasAnswer → Brush (for question dot nav) ─────────────────────────────────

[ValueConversion(typeof(bool), typeof(Brush))]
public class AnsweredToBrushConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
        => value is bool b && b
            ? new SolidColorBrush(Color.FromRgb(94, 106, 210))
            : new SolidColorBrush(Color.FromRgb(226, 232, 240));

    public object ConvertBack(object v, Type t, object p, CultureInfo c) => Binding.DoNothing;
}

// ─── Percentage → Letter Grade ────────────────────────────────────────────────

[ValueConversion(typeof(double), typeof(string))]
public class PercentToGradeConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
    {
        var pct = value is double d ? d : (value is int i ? (double)i : 0.0);
        return pct switch
        {
            >= 90 => "5",
            >= 75 => "4",
            >= 60 => "3",
            _     => "2"
        };
    }

    public object ConvertBack(object v, Type t, object p, CultureInfo c) => Binding.DoNothing;
}

// ─── ActiveTab → Button Style (подсветка активной вкладки) ───────────────────
//
// Использование в XAML:
//   <Button Style="{Binding ActiveTab,
//                   Converter={StaticResource TabToStyleConverter},
//                   ConverterParameter=Home}"/>
//
// Возвращает NavTabButtonActive, если ActiveTab == ConverterParameter,
// иначе — NavTabButton.

[ValueConversion(typeof(string), typeof(Style))]
public class TabToStyleConverter : IValueConverter
{
    public object Convert(object value, Type t, object parameter, CultureInfo c)
    {
        var activeTab = value?.ToString() ?? "";
        var tabKey    = parameter?.ToString() ?? "";
        var isActive  = activeTab.Equals(tabKey, StringComparison.OrdinalIgnoreCase);

        // Берём стиль из System.Windows.Application.Current.Resources
        var key = isActive ? "NavTabButtonActive" : "NavTabButton";
        return System.Windows.Application.Current.Resources[key] as Style
               ?? new Style(typeof(System.Windows.Controls.Button));
    }

    public object ConvertBack(object v, Type t, object p, CultureInfo c) => Binding.DoNothing;
}

// ─── Streak (int) → Foreground brush ─────────────────────────────────────────
// streak > 0 → зелёный, иначе серый

[ValueConversion(typeof(int), typeof(Brush))]
public class StreakToColorConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
        => value is int i && i > 0
            ? new SolidColorBrush(Color.FromRgb(34, 197, 94))   // green-500
            : new SolidColorBrush(Color.FromRgb(148, 163, 184)); // slate-400

    public object ConvertBack(object v, Type t, object p, CultureInfo c) => Binding.DoNothing;
}

// ─── Bool → Opacity (1.0 active / 0.55 inactive) ─────────────────────────────

[ValueConversion(typeof(bool), typeof(double))]
public class BoolToOpacityConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
        => value is bool b && b ? 1.0 : 0.55;

    public object ConvertBack(object v, Type t, object p, CultureInfo c) => Binding.DoNothing;
}

// ─── ActivityDay.Count → Bar height (0-80px, max=10 actions) ─────────────────

[ValueConversion(typeof(int), typeof(double))]
public class ActivityCountToHeightConverter : IValueConverter
{
    private const double MaxHeight = 72.0;
    private const int    MaxCount  = 10;

    public object Convert(object value, Type t, object p, CultureInfo c)
    {
        var count = value is int i ? i : 0;
        if (count <= 0) return 4.0; // MinHeight
        var ratio  = Math.Min(count / (double)MaxCount, 1.0);
        return Math.Max(4.0, ratio * MaxHeight);
    }

    public object ConvertBack(object v, Type t, object p, CultureInfo c) => Binding.DoNothing;
}

// ─── ScorePoint.Percent → Y position in chart (0-100 → 0-120 px inverted) ────

[ValueConversion(typeof(double), typeof(double))]
public class PercentToBarHeightConverter : IValueConverter
{
    private const double ChartHeight = 120.0;
    public object Convert(object value, Type t, object p, CultureInfo c)
    {
        var pct = value is double d ? d : 0.0;
        return Math.Max(2.0, pct / 100.0 * ChartHeight);
    }
    public object ConvertBack(object v, Type t, object p, CultureInfo c) => Binding.DoNothing;
}

// ─── HeatCell.Level → Background color ───────────────────────────────────────

[ValueConversion(typeof(int), typeof(Brush))]
public class HeatLevelToBrushConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
    {
        int level = value is int i ? i : 0;
        // Use theme brushes so heatmap adapts to light/dark theme
        var res = System.Windows.Application.Current.Resources;
        return level switch
        {
            1 => res["AccentLightBrush"] as SolidColorBrush
                 ?? new SolidColorBrush(Color.FromRgb(0xBB, 0xF7, 0xD0)),
            2 => new SolidColorBrush(Color.FromRgb(0x22, 0xC5, 0x5E)),  // green-500 — одинаково в обеих темах
            3 => new SolidColorBrush(Color.FromRgb(0x15, 0x80, 0x3D)),  // green-700 — одинаково в обеих темах
            _ => res["HeatLevel0Brush"] as SolidColorBrush
                 ?? new SolidColorBrush(Color.FromRgb(0x27, 0x27, 0x3A)),
        };
    }
    public object ConvertBack(object v, Type t, object p, CultureInfo c) => Binding.DoNothing;
}

/// <summary>
/// Конвертирует bool в одну из двух строк.
/// ConverterParameter="трueText|falseText"
/// Пример: ConverterParameter='📝|📄'
/// </summary>
public class BoolToStringConverter : IValueConverter
{
    public object Convert(object v, Type t, object p, CultureInfo c)
    {
        var parts = (p as string ?? "|").Split('|');
        var trueText  = parts.Length > 0 ? parts[0] : string.Empty;
        var falseText = parts.Length > 1 ? parts[1] : string.Empty;
        return v is true ? trueText : falseText;
    }
    public object ConvertBack(object v, Type t, object p, CultureInfo c) => Binding.DoNothing;
}

/// <summary>
/// null → Cursors.Arrow, non-null → Cursors.Hand
/// Используется в Breadcrumb для кликабельных элементов.
/// </summary>
public class NullToCursorConverter : IValueConverter
{
    public object Convert(object v, Type t, object p, CultureInfo c)
        => v is null
            ? System.Windows.Input.Cursors.Arrow
            : System.Windows.Input.Cursors.Hand;

    public object ConvertBack(object v, Type t, object p, CultureInfo c) => Binding.DoNothing;
}
