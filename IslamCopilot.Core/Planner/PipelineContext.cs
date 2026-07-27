using IslamCopilot.Core.Models;
using IslamCopilot.Core.Models.DTOs;

namespace IslamCopilot.Core.Planner;

/// <summary>
/// Carrier passed through every pipeline phase.
/// Each phase mutates it by adding its output.
/// </summary>
public sealed class PipelineContext
{
    // ── Phase 0: Input ──
    public required QueryUnderstandingResult Query { get; init; }
    public required CancellationToken CancellationToken { get; init; }

    // ── Phase 1: Estimate ──
    public ResourceEstimate? Estimate { get; set; }

    /// <summary>
    /// Human-readable status message emitted after the estimate phase.
    /// Written to the output stream immediately so the user sees progress.
    /// Examples: "Searching 124 hadiths from Sahih Bukhari…"
    /// </summary>
    public string? StatusMessage { get; set; }

    // ── Phase 2: Strategy Selection ──
    public ProcessingStrategy SelectedStrategy { get; set; } = ProcessingStrategy.Direct;

    // ── Phase 3: Execution ──
    public RetrievalResult? RawRetrieval { get; set; }

    // ── Phase 4: Assembly ──
    public string? FinalContext { get; set; }

    // ── Telemetry (accumulated across phases) ──
    public PipelineTelemetry Telemetry { get; } = new();
}
