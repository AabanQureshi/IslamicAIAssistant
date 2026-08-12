namespace IslamCopilot.Common.Enums;

/// <summary>Supported content languages for CMS pages, stored as the row's Language code.
/// Ordered by editor-tab precedence; English is the render fallback when a language is missing.</summary>
public static class ContentLanguages
{
    public const string English = "en";
    public const string Urdu = "ur";
    public const string Arabic = "ar";
    public const string RomanUrdu = "romanUr";

    /// <summary>Editor tab source of truth — order here is the tab order in the CMS editor.</summary>
    public static readonly string[] All = [English, Urdu, Arabic, RomanUrdu];
}