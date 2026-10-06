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

            // SourceId is "{BookId}:{ChapterId}:{HadithNumber}" (new rows) or
            // "{BookId}:{HadithNumber}" (rows saved before the chapter was included).
            case ContentType.Hadith when parts.Length >= 3
                && int.TryParse(parts[0], out var book3)
                && int.TryParse(parts[1], out var chapter)
                && parts[2].Length > 0:
                return $"/app/hadith/{book3}/{chapter}/{parts[2]}";

            // 2-part hadith id — no chapter stored, so land on the book's chapter list.
            case ContentType.Hadith when parts.Length >= 1 && int.TryParse(parts[0], out var bookId):
                return $"/app/hadith/{bookId}";

            // A known type should always navigate somewhere rather than dead-clicking —
            // fall back to the type's index page when the id is unparseable/legacy junk.
            case ContentType.Quran:
                return "/app/quran";

            case ContentType.Hadith:
                return "/app/hadith";

            case ContentType.Conversation:
                return "/app/chat";

            default:
                return null;
        }
    }
}
