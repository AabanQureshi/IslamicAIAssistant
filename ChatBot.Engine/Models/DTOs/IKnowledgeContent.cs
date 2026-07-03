using System;
using System.Collections.Generic;
using System.Text;

namespace ChatBot.Engine.Models.DTOs
{
    public interface IKnowledgeContent
    {
        public string BuildContext();
    }
    public class RetrievalResult
    {
        public IEnumerable<IKnowledgeContent> Contents { get; init; } = [];

        public Dictionary<string, object> Metadata { get; init; } = [];
    }
}
