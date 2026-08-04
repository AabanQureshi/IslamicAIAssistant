using IslamCopilot.AI.Utilities;

namespace IslamCopilot.AI.Tests;

public class ChainReferenceTests
{
    [Fact]
    public void IsOnly_ShortTranslationContainingSimilarHadith_ReturnsTrue()
    {
        // A bare cross-reference — "A similar hadith has been narrated by..." carries
        // no actual matn, so it must be filtered.
        Assert.True(ChainReference.IsOnly("A similar hadith has been narrated by another chain."));
        Assert.True(ChainReference.IsOnly("A similar hadith has been narrated by Ibn Umar with the same chain of transmitters."));
    }

    [Fact]
    public void IsOnly_LongTranslationContainingSimilarHadith_ReturnsFalse()
    {
        // Length guard (>120 chars) keeps real matn even when a chain phrase appears
        // somewhere inside the body.
        var text = new string('x', 100) + " a similar hadith " + new string('y', 100);
        Assert.True(text.Length > 120);

        Assert.False(ChainReference.IsOnly(text));
    }

    [Fact]
    public void IsOnly_NormalHadithText_ReturnsFalse()
    {
        Assert.False(ChainReference.IsOnly(
            "The Messenger of Allah said, 'None of you truly believes until he loves for his brother what he loves for himself.'"));
    }

    [Fact]
    public void IsOnly_EmptyOrNull_ReturnsTrue()
    {
        Assert.True(ChainReference.IsOnly(""));
        Assert.True(ChainReference.IsOnly(null));
        Assert.True(ChainReference.IsOnly("   "));
    }

    [Fact]
    public void IsOnly_ShortTextUsingMursalReportPattern_ReturnsTrue()
    {
        Assert.True(ChainReference.IsOnly("This is a mursal report of the same narration."));
    }
}
