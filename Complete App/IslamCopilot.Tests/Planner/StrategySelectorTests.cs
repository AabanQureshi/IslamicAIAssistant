using IslamCopilot.AI.Planner;
using Xunit;

namespace IslamCopilot.Tests.Planner;

public class StrategySelectorTests
{
    private readonly StrategySelector _selector = new();

    [Theory]
    [InlineData(0, ProcessingStrategy.Direct)]
    [InlineData(1, ProcessingStrategy.Direct)]
    [InlineData(30, ProcessingStrategy.Direct)]
    [InlineData(31, ProcessingStrategy.Ranked)]
    [InlineData(100, ProcessingStrategy.Ranked)]
    [InlineData(101, ProcessingStrategy.Categorized)]
    [InlineData(1000, ProcessingStrategy.Categorized)]
    [InlineData(1001, ProcessingStrategy.Structured)]
    [InlineData(100000, ProcessingStrategy.Structured)]
    public void Select_MatchesVolumeThresholds(int count, ProcessingStrategy expected)
    {
        var estimate = new ResourceEstimate { EstimatedCount = count };
        Assert.Equal(expected, _selector.Select(estimate));
    }
}
