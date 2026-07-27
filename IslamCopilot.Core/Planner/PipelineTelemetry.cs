using System.Diagnostics;

namespace IslamCopilot.Core.Planner;

/// <summary>
/// Timing accumulator for one pipeline phase.
/// </summary>
public sealed class StageTimer
{
    private readonly string _name;
    private readonly Stopwatch _sw = new();

    public string Name => _name;
    public long ElapsedMilliseconds => _sw.ElapsedMilliseconds;

    public StageTimer(string name) => _name = name;

    public void Start() => _sw.Restart();
    public void Stop() => _sw.Stop();
}

/// <summary>
/// Structured timing snapshot from a completed pipeline run.
/// </summary>
public sealed class PipelineSnapshot
{
    public long EstimateMs { get; init; }
    public long StrategyMs { get; init; }
    public long ExecuteMs { get; init; }
    public long AssembleMs { get; init; }
    public long TotalMs { get; init; }
    public string StrategyName { get; set; } = "Unknown";

    public override string ToString()
        => $"Pipeline ({StrategyName}): Estimate={EstimateMs}ms | Strategy={StrategyMs}ms | Execute={ExecuteMs}ms | Assemble={AssembleMs}ms | Total={TotalMs}ms";
}

/// <summary>
/// Structured timing data for each pipeline stage.
/// </summary>
public sealed class PipelineTelemetry
{
    public StageTimer EstimateTimer { get; } = new("Estimate");
    public StageTimer StrategyTimer { get; } = new("StrategySelection");
    public StageTimer ExecuteTimer { get; } = new("Execute");
    public StageTimer AssembleTimer { get; } = new("Assemble");
    public StageTimer TotalTimer { get; } = new("Total");

    public PipelineSnapshot Snapshot()
    {
        return new PipelineSnapshot
        {
            EstimateMs = EstimateTimer.ElapsedMilliseconds,
            StrategyMs = StrategyTimer.ElapsedMilliseconds,
            ExecuteMs = ExecuteTimer.ElapsedMilliseconds,
            AssembleMs = AssembleTimer.ElapsedMilliseconds,
            TotalMs = TotalTimer.ElapsedMilliseconds
        };
    }
}
