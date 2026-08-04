using IslamCopilot.AI.Utilities;

namespace IslamCopilot.AI.Tests;

public class TextChunkerTests
{
    [Fact]
    public void Chunk_AtMaxLengthPlusTolerance_PassesThroughAsSingleChunk()
    {
        // Guard: text.Length <= maxLength(3000) + tolerance(200) = 3200 -> single chunk.
        var text = new string('a', 3200);

        var chunks = TextChunker.Chunk(text);

        Assert.Single(chunks);
        Assert.Equal(text, chunks[0]);
    }

    [Fact]
    public void Chunk_3500CharsNoPunctuation_SplitsIntoTwoNonEmptyChunksCoveringText()
    {
        var text = new string('b', 3500);

        var chunks = TextChunker.Chunk(text);

        Assert.Equal(2, chunks.Count);
        Assert.All(chunks, c => Assert.NotEmpty(c));

        // With overlap (300) the concatenation covers every original character.
        var combined = string.Concat(chunks);
        Assert.Contains(text, combined);
    }

    [Fact]
    public void Chunk_OverlapExceedingMaxLength_TerminatesInsteadOfLooping()
    {
        // Regression: the old Math.Max(0, end - overlap) could reset start to 0
        // when overlap > maxLength, producing an infinite loop. The fix never
        // advances backwards.
        var text = new string('c', 500);

        var chunks = TextChunker.Chunk(text, maxLength: 100, overlap: 300);

        // 500 / 100 = 5 clean cuts, no overlap possible.
        Assert.Equal(5, chunks.Count);
        Assert.All(chunks, c => Assert.NotEmpty(c));
    }

    [Fact]
    public void Chunk_EmptyOrWhitespace_ReturnsEmpty()
    {
        Assert.Empty(TextChunker.Chunk(""));
        Assert.Empty(TextChunker.Chunk("   "));
        Assert.Empty(TextChunker.Chunk(null!));
    }
}
