using ChatBot.Engine.Models.Enums;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace ChatBot.Engine.Models
{
    public class QueryUnderstandingResult
    {
        public QueryIntent Intent { get; set; }

        public QueryOperation Operation { get; set; }

        public QueryLanguage Language { get; set; }

        public RetrievalInfo Retrieval { get; set; } = new();

        public QueryEntities Entities { get; set; } = new();
    }

    
}
