using IslamCopilot.AI.Models.DTOs;
using IslamCopilot.AI.Models.Enums;
using IslamCopilot.Server.DataServices.Features.AI.Chat;
using Xunit;

namespace IslamCopilot.Tests.Chat;

public class CreditCalculatorTests
{
    [Fact]
    public void CalculateCredits_RoundsUpToAtLeastOne()
    {
        var calc = new CreditCalculator(null!, new AiCreditsOptions()); // pure method — no DB needed
        Assert.Equal(1, calc.CalculateCredits(0));
        Assert.Equal(1, calc.CalculateCredits(100));
        Assert.Equal(1, calc.CalculateCredits(1000));
        Assert.Equal(2, calc.CalculateCredits(1001));
        Assert.Equal(10, calc.CalculateCredits(10000));
    }
}

public class ResponseValidatorTests
{
    [Fact]
    public void IsVerified_TrueForGreetingAndMetadata()
    {
        Assert.True(ResponseValidator.IsVerified(QueryOperation.Greeting, []));
        Assert.True(ResponseValidator.IsVerified(QueryOperation.MetadataLookup, []));
    }

    [Fact]
    public void IsVerified_FalseForSearchWithoutEvidence()
    {
        Assert.False(ResponseValidator.IsVerified(QueryOperation.SearchQuran, []));
        Assert.False(ResponseValidator.IsVerified(QueryOperation.ExplainAyah, []));
    }

    [Fact]
    public void IsVerified_TrueWhenEvidencePresent()
    {
        var content = new AyahContent { SurahNumber = 2, AyahNumber = 255 };
        Assert.True(ResponseValidator.IsVerified(QueryOperation.ExplainAyah, [content]));
    }
}
