namespace IslamCopilot.ServiceContracts.Features.Knowledge;

public class SurahModel
{
    public int Id { get; set; }
    public int Number { get; set; }
    public string NameArabic { get; set; } = string.Empty;
    public string NameTransliteration { get; set; } = string.Empty;
    public string NameEnglish { get; set; } = string.Empty;
    public string RevelationType { get; set; } = string.Empty;
    public int TotalAyahs { get; set; }
    public int RevelationOrder { get; set; }
    public int Rukus { get; set; }
}

public class AyahModel
{
    public long Id { get; set; }
    public int SurahNumber { get; set; }
    public string SurahName { get; set; } = string.Empty;
    public int AyahNumber { get; set; }
    public string TextArabic { get; set; } = string.Empty;
    public string? Translation { get; set; }
    public string? Tafsir { get; set; }
    public string TranslationLanguage { get; set; } = "en";

    // Reading metadata — carried on the ayah so the reader never needs a
    // second per-ayah fetch for the context panel.
    public int Juz { get; set; }
    public int Manzil { get; set; }
    public int Ruku { get; set; }
    public int HizbQuarter { get; set; }
    public bool Sajda { get; set; }
    public string? SajdaType { get; set; }
}

public class AyahMetadataModel
{
    public int Juz { get; set; }
    public int Manzil { get; set; }
    public int Ruku { get; set; }
    public int HizbQuarter { get; set; }
    public bool Sajda { get; set; }
    public string? SajdaType { get; set; }
}

public class HadithBookModel
{
    public int Id { get; set; }
    public string BookName { get; set; } = string.Empty;
    public string WriterName { get; set; } = string.Empty;
    public string? WriterDeath { get; set; }
    public string Slug { get; set; } = string.Empty;
    public int? HadithsCount { get; set; }
    public int? ChaptersCount { get; set; }
}

public class HadithChapterModel
{
    public int Id { get; set; }
    public int BookId { get; set; }
    public int ChapterNumber { get; set; }
    public string? TitleEnglish { get; set; }
    public string? TitleArabic { get; set; }
    public string? TitleUrdu { get; set; }
}

public class HadithModel
{
    public long Id { get; set; }
    public string Book { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public string? ChapterTitle { get; set; }
    public string HadithNumber { get; set; } = string.Empty;
    public string? Narrator { get; set; }
    public string? TextArabic { get; set; }
    public string? Translation { get; set; }
    public string? Grade { get; set; }
    public int? BookId { get; set; }
    public int? ChapterId { get; set; }
    public string TranslationLanguage { get; set; } = "en";
}

public sealed class AyahSearchResult
{
    public int SurahNumber { get; init; }
    public int AyahNumber { get; init; }
    public string SurahName { get; init; } = string.Empty;
    public string Snippet { get; init; } = string.Empty;
    public string Language { get; init; } = string.Empty;
}

public sealed class HadithSearchResult
{
    public int BookId { get; init; }
    public int? ChapterId { get; init; }
    public string Book { get; init; } = string.Empty;
    public string HadithNumber { get; init; } = string.Empty;
    public string Snippet { get; init; } = string.Empty;
}
