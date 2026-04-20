// ─── TopicView.xaml.cs ────────────────────────────────────────────────────────
// Файл: src/Presentation/Views/TopicView.xaml.cs

using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using EduMethodApp.Application.ViewModels;
using EduMethodApp.Core.Enums;

namespace EduMethodApp.Presentation.Views;

public partial class TopicView : UserControl
{
    public TopicView() => InitializeComponent();

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is not TopicViewModel vm) return;

        vm.LoadCommand.Execute(null);
        vm.StartReadTimer();

        vm.PropertyChanged += (_, args) =>
        {
            switch (args.PropertyName)
            {
                case nameof(TopicViewModel.Topic) when vm.Topic is not null:
                    RenderContent(vm.Topic.Content, vm.Topic.ContentFormat, vm.IsPlainText);
                    vm.RefreshStaleFlag();
                    break;
                case nameof(TopicViewModel.IsPlainText) when vm.Topic is not null:
                    RenderContent(vm.Topic.Content, vm.Topic.ContentFormat, vm.IsPlainText);
                    break;
            }
        };
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is TopicViewModel vm)
        {
            vm.StopPomodoro();
            vm.StopReadTimer();
        }
    }

    private void OnChatKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && !Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
        {
            if (DataContext is TopicViewModel vm)
                vm.SendChatCommand.Execute(null);
            e.Handled = true;
        }
    }

    // ── Рендер контента ──────────────────────────────────────────────────────

    private void RenderContent(string content, ContentFormat format, bool plainText)
    {
        var doc = new FlowDocument
        {
            FontFamily  = new FontFamily("Segoe UI"),
            FontSize    = 14,
            Foreground  = (Brush)FindResource("TextPrimaryBrush"),
            PagePadding = new Thickness(0),
            LineHeight  = 22
        };

        if (plainText)
        {
            // Режим «Только текст» — убираем все Markdown-символы
            var stripped = StripMarkdown(content);
            doc.Blocks.Add(new Paragraph(new Run(stripped))
            {
                LineHeight  = 24,
                FontSize    = 15,
                FontFamily  = new FontFamily("Segoe UI")
            });
        }
        else if (format == ContentFormat.Markdown)
        {
            RenderMarkdown(content, doc);
        }
        else
        {
            doc.Blocks.Add(new Paragraph(new Run(content)));
        }

        ContentBox.Document = doc;
    }

    /// <summary>Удаляет Markdown-разметку, оставляет чистый текст.</summary>
    private static string StripMarkdown(string md)
    {
        if (string.IsNullOrEmpty(md)) return md;
        // Убираем заголовки ###, ##, #
        md = Regex.Replace(md, @"^#{1,3}\s+", "", RegexOptions.Multiline);
        // Убираем **bold**, *italic*, `code`
        md = Regex.Replace(md, @"\*\*(.+?)\*\*", "$1");
        md = Regex.Replace(md, @"\*(.+?)\*",     "$1");
        md = Regex.Replace(md, @"`(.+?)`",        "$1");
        // Убираем разделители таблиц
        md = Regex.Replace(md, @"^\|[\s\-|:]+\|$", "", RegexOptions.Multiline);
        // Убираем символы таблиц (вертикальные черты)
        md = Regex.Replace(md, @"^\|(.+)\|$", m =>
            string.Join("  ", m.Value.Trim('|').Split('|').Select(c => c.Trim())),
            RegexOptions.Multiline);
        // Убираем блоки кода
        md = Regex.Replace(md, @"```[\s\S]*?```", "[код]");
        // Убираем маркеры списков
        md = Regex.Replace(md, @"^[\-\*]\s+", "• ", RegexOptions.Multiline);
        md = Regex.Replace(md, @"^\d+\.\s+",  "",   RegexOptions.Multiline);
        return md.Trim();
    }

    // ── Markdown renderer (без изменений из оригинального файла) ─────────────

    private static void RenderMarkdown(string md, FlowDocument doc)
    {
        var lines = md.Split('\n');
        var inCodeBlock = false;
        var codeLines   = new List<string>();

        foreach (var raw in lines)
        {
            var line = raw.TrimEnd();

            if (line.StartsWith("```"))
            {
                if (!inCodeBlock) { inCodeBlock = true; codeLines.Clear(); }
                else
                {
                    inCodeBlock = false;
                    var codeText  = string.Join("\n", codeLines);
                    var section   = new Section();
                    var codePara  = new Paragraph(new Run(codeText))
                    {
                        FontFamily = new FontFamily("Consolas, Courier New"),
                        FontSize   = 12,
                        Foreground = new SolidColorBrush(Color.FromRgb(226, 232, 240)),
                        Background = new SolidColorBrush(Color.FromRgb(30, 32, 51)),
                        Padding    = new Thickness(16, 10, 16, 10),
                        Margin     = new Thickness(0, 4, 0, 12),
                        LineHeight = 20
                    };
                    section.Blocks.Add(codePara);
                    doc.Blocks.Add(section);
                }
                continue;
            }

            if (inCodeBlock) { codeLines.Add(raw); continue; }

            if (line.StartsWith("### ")) { doc.Blocks.Add(MakeHeading(line[4..], 16, FontWeights.SemiBold, new Thickness(0, 16, 0, 6)));  continue; }
            if (line.StartsWith("## "))  { doc.Blocks.Add(MakeHeading(line[3..], 18, FontWeights.Bold,     new Thickness(0, 20, 0, 8)));  continue; }
            if (line.StartsWith("# "))   { doc.Blocks.Add(MakeHeading(line[2..], 22, FontWeights.Bold,     new Thickness(0, 24, 0, 10))); continue; }

            if (line.StartsWith("|"))
            {
                if (Regex.IsMatch(line, @"^\|[\s\-|:]+\|$")) continue;
                var cells = line.Trim('|').Split('|').Select(c => c.Trim()).ToArray();
                var table = new Table { CellSpacing = 0, Margin = new Thickness(0, 4, 0, 4) };
                foreach (var _ in cells) table.Columns.Add(new TableColumn());
                var rg  = new TableRowGroup();
                var row = new TableRow();
                foreach (var cell in cells)
                {
                    var tc = new TableCell(new Paragraph(new Run(cell)))
                    {
                        Padding         = new Thickness(8, 4, 8, 4),
                        BorderBrush     = new SolidColorBrush(Color.FromRgb(226, 232, 240)),
                        BorderThickness = new Thickness(0, 0, 1, 1)
                    };
                    row.Cells.Add(tc);
                }
                rg.Rows.Add(row);
                table.RowGroups.Add(rg);
                doc.Blocks.Add(table);
                continue;
            }

            if (line.StartsWith("- ") || line.StartsWith("* "))
            {
                var list = new List { MarkerStyle = TextMarkerStyle.Disc, Margin = new Thickness(16, 2, 0, 2) };
                list.ListItems.Add(new ListItem(new Paragraph(InlineFromMarkdown(line[2..]))));
                doc.Blocks.Add(list);
                continue;
            }

            if (Regex.IsMatch(line, @"^\d+\. "))
            {
                var text = Regex.Replace(line, @"^\d+\. ", "");
                var list = new List { MarkerStyle = TextMarkerStyle.Decimal, Margin = new Thickness(16, 2, 0, 2) };
                list.ListItems.Add(new ListItem(new Paragraph(InlineFromMarkdown(text))));
                doc.Blocks.Add(list);
                continue;
            }

            if (string.IsNullOrWhiteSpace(line))
            {
                doc.Blocks.Add(new Paragraph { Margin = new Thickness(0, 4, 0, 0) });
                continue;
            }

            doc.Blocks.Add(new Paragraph(InlineFromMarkdown(line)) { Margin = new Thickness(0, 0, 0, 4) });
        }
    }

    private static Paragraph MakeHeading(string text, double size, FontWeight weight, Thickness margin)
        => new(new Run(text)) { FontSize = size, FontWeight = weight, Margin = margin };

    private static Inline InlineFromMarkdown(string text)
    {
        var span     = new Span();
        var patterns = new[]
        {
            (@"\*\*(.+?)\*\*", "bold"),
            (@"\*(.+?)\*",     "italic"),
            (@"`(.+?)`",       "code")
        };

        int pos = 0;
        while (pos < text.Length)
        {
            int earliest = text.Length;
            string? matchType = null;
            System.Text.RegularExpressions.Match? bestMatch = null;

            foreach (var (pattern, type) in patterns)
            {
                var m = Regex.Match(text[pos..], pattern);
                if (m.Success && pos + m.Index < earliest)
                {
                    earliest  = pos + m.Index;
                    matchType = type;
                    bestMatch = m;
                }
            }

            if (bestMatch is null) { span.Inlines.Add(new Run(text[pos..])); break; }
            if (earliest > pos) span.Inlines.Add(new Run(text[pos..earliest]));

            var inner = bestMatch.Groups[1].Value;
            Inline inl = matchType switch
            {
                "bold"   => new Bold(new Run(inner)),
                "italic" => new Italic(new Run(inner)),
                "code"   => new Run(inner)
                {
                    FontFamily = new FontFamily("Consolas"),
                    Background = new SolidColorBrush(Color.FromRgb(240, 241, 255)),
                    Foreground = new SolidColorBrush(Color.FromRgb(94, 106, 210))
                },
                _ => new Run(inner)
            };
            span.Inlines.Add(inl);
            pos = earliest + bestMatch.Length;
        }

        return span;
    }
}
