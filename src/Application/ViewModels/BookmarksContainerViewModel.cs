// ─── BookmarksContainerViewModel.cs ──────────────────────────────────────────
// Файл: src/Application/ViewModels/BookmarksContainerViewModel.cs
//
// DataContext для BookmarksView.
// Оборачивает BookmarksViewModel и SpacedRepetitionViewModel в одну ViewModel,
// чтобы View мог биндиться на {Binding Bookmarks.xxx} и {Binding Spaced.xxx}.

namespace EduMethodApp.Application.ViewModels;

public sealed class BookmarksContainerViewModel : BaseViewModel
{
    public BookmarksViewModel        Bookmarks { get; }
    public SpacedRepetitionViewModel Spaced    { get; }

    public BookmarksContainerViewModel(
        BookmarksViewModel        bookmarks,
        SpacedRepetitionViewModel spaced)
    {
        Bookmarks = bookmarks;
        Spaced    = spaced;
    }
}
