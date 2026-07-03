using ChatBot.Engine.Models.Enums;

namespace ChatBot.Engine.Models
{
    public class RetrievalInfo
    {
        public RetrievalStrategy Strategy { get; set; }

        public string ElaboratedQuery { get; set; } = string.Empty;
        public string OriginalQuery { get; set; } = string.Empty;
    }
}
