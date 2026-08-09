using IslamCopilot.Common.Enums;

namespace IslamCopilot.WebPortal.Client.Pages.Library;

/// <summary>
/// Maps a saved favorite/bookmark SourceId to the deep-link route that opens the
/// underlying Quran ayah or Hadith page. Returns null when the id can't be parsed
/// (or the type has no deep target) so the caller can ignore the click.
/// </summary>
internal static class LibraryNavigation
{
    public static string? Target(ContentType type, string sourceId)
    {
        var parts = sourceId.Split(':');
        switch (type)
        {
            // SourceId is "{Number}:{Ayah}" — e.g. "2:255".
            case ContentType.Quran when parts.Length == 2
                && int.TryParse(parts[0], out var number)
                && int.TryParse(parts[1], out var ayah):
                return $"/app/quran/{number}/{ayah}";

            // SourceId is "{BookId}:{HadithNumber}" — the ChapterId is not stored, so
            // deep-link to the book's chapter list (the closest safe target).
            case ContentType.Hadith when parts.Length >= 1 && int.TryParse(parts[0], out var bookId):
                return $"/app/hadith/{bookId}";

            case ContentType.Conversation:
                return "/app/chat";

            default:
                return null;
        }
    }
}
