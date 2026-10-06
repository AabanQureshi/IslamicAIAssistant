using System.Reflection;
using IslamCopilot.AI.ChatClients;

namespace IslamCopilot.AI.Tests;

/// <summary>
/// The QUE fix re-truncates an over-long elaboratedQuery (>50 chars) down to a
/// short keyword list. The public path requires a live LLM; the truncation
/// itself is a private static method, exercised here via reflection.
/// </summary>
public class QueryUnderstandingTruncationTests
{
    private static readonly MethodInfo TruncateQuery =
        typeof(QueryUnderstandingEngine).GetMethod("TruncateQuery", BindingFlags.NonPublic | BindingFlags.Static)
        ?? throw new MissingMethodException(nameof(QueryUnderstandingEngine), "TruncateQuery");

    private static string Truncate(string raw)
        => (string)TruncateQuery.Invoke(null, [raw])!;

    [Fact]
    public void TruncateQuery_LongKeywordStuffedInput_CollapsesToAtMost8Terms()
    {
        var raw = "Musa verses Quran mentions prophet Musa stories Musa in Quran " +
                  "Musa Ayahs related to Musa Quranic verses about Musa";

        var result = Truncate(raw);
        var terms = result.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        Assert.True(raw.Length > 50);
        Assert.InRange(terms.Length, 1, 8);
        Assert.True(result.Length < raw.Length, "Truncation must shorten the input.");
    }

    [Fact]
    public void TruncateQuery_OnlyKeepsMeaningfulTerms()
    {
        var result = Truncate("verses about the and of Musa Quran mentions prophet stories");
        var terms = result.Split(' ');

        Assert.True(terms.All(t => t.Length > 2), "Stop words (<=2 chars) must be dropped.");
        Assert.True(terms.All(t => t.All(char.IsLetterOrDigit)), "Terms must be punctuation-free.");
    }

    [Fact]
    public void TruncateQuery_DeduplicatesAndLowercases()
    {
        var result = Truncate("Musa Musa QURAN quran fasting FASTING Musa");

        Assert.Equal("fasting musa", result);
    }

    [Fact]
    public void TruncateQuery_ShortWellFormedQuery_KeepsAllTerms()
    {
        // Preserve meaningful topics, ordered by specificity; source labels are domain filler.
        var result = Truncate("patience fasting");
        var terms = result.Split(' ');

        Assert.Equal(2, terms.Length);
        Assert.Contains("patience", terms);
        Assert.Contains("fasting", terms);
        Assert.Equal("patience fasting", result);
    }
}
