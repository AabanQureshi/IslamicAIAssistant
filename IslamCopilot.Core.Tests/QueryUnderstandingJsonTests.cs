using System.Reflection;
using System.Text.Json;
using IslamCopilot.AI.ChatClients;
using IslamCopilot.AI.Models;
using IslamCopilot.AI.Models.Enums;

namespace IslamCopilot.AI.Tests;

/// <summary>
/// The QUE fix (dev-que-json-retry) owns the JSON parse instead of relying on the
/// typed MEAI GetResponseAsync&lt;T&gt; which throws InvalidOperationException on empty
/// text ("The response did not contain JSON to be deserialized."). The extract-and-parse
/// helper is a private static method, exercised here via reflection.
/// </summary>
public class QueryUnderstandingJsonTests
{
    private static readonly MethodInfo TryParse =
        typeof(QueryUnderstandingEngine).GetMethod("TryParseQueJson", BindingFlags.NonPublic | BindingFlags.Static)
        ?? throw new MissingMethodException(nameof(QueryUnderstandingEngine), "TryParseQueJson");

    private static bool Parse(string? text, out QueryUnderstandingResult? result)
    {
        var args = new object?[] { text, null };
        var ok = (bool)TryParse.Invoke(null, args)!;
        result = (QueryUnderstandingResult?)args[1];
        return ok;
    }

    [Fact]
    public void TryParse_JsonWrappedInFences_ParsesAndBindsCamelCase()
    {
        var text = """
            ```json
            {"intent":"Semantic","operation":"SearchQuran","language":"English","retrieval":{"strategy":"Semantic","elaboratedQuery":"musa prophet quran"},"entities":{"surah":null,"ayah":null,"book":null,"chapter":null,"hadithNumber":null,"topic":null,"scholar":null}}
            ```
            """;

        var ok = Parse(text, out var result);

        Assert.True(ok);
        Assert.NotNull(result);
        Assert.Equal(QueryIntent.Semantic, result!.Intent);
        Assert.Equal(QueryOperation.SearchQuran, result.Operation);
        Assert.Equal("musa prophet quran", result.Retrieval.ElaboratedQuery);
    }

    [Fact]
    public void TryParse_LeadingProseBeforeJson_RecoversTheObject()
    {
        var text = "Sure! Here is the JSON you asked for:\n{\"intent\":\"Reference\",\"operation\":\"ExplainAyah\",\"language\":\"English\",\"retrieval\":{\"strategy\":\"Reference\",\"elaboratedQuery\":\"al baqarah 2 255\"},\"entities\":{\"surah\":2,\"ayah\":255}}";

        var ok = Parse(text, out var result);

        Assert.True(ok);
        Assert.Equal(QueryIntent.Reference, result!.Intent);
        Assert.Equal(QueryOperation.ExplainAyah, result.Operation);
        Assert.Equal(2, result.Entities.Surah);
        Assert.Equal(255, result.Entities.Ayah);
    }

    [Fact]
    public void TryParse_EmptyOrWhitespace_ReturnsFalse()
    {
        Assert.False(Parse(null, out _));
        Assert.False(Parse("", out _));
        Assert.False(Parse("   ", out _));
    }

    [Fact]
    public void TryParse_PureProseOrTruncatedJson_ReturnsFalse()
    {
        Assert.False(Parse("I am sorry, I cannot answer that question.", out _));
        // Truncated mid-object: fence opens but never closes and content is not JSON.
        Assert.False(Parse("{\"intent\":\"Semantic\",\"operation\":\"SearchQ", out _));
    }

    [Fact]
    public void TryParse_EmptyObjectJson_TreatedAsParseSuccess()
    {
        // A valid all-default "{}" is a successful parse (result non-null), NOT a crash.
        var ok = Parse("{}", out var result);

        Assert.True(ok);
        Assert.NotNull(result);
    }
}
