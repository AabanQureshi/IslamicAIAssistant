using IslamCopilot.AI.Models.Enums;

namespace IslamCopilot.AI.Models;

public class RetrievalInfo
{
    public RetrievalStrategy Strategy { get; set; }

    public string ElaboratedQuery { get; set; } = string.Empty;
    public string OriginalQuery { get; set; } = string.Empty;
}
