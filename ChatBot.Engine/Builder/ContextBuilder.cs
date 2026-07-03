using ChatBot.Engine.Models.DTOs;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace ChatBot.Engine.Builder
{
    public class ContextBuilder
    {
        public string BuildContext(
    string originalQuery,
    string elaboratedQuery,
    RetrievalResult retrievalResult)
        {
            var sb = new StringBuilder();

            sb.AppendLine("========================================");
            sb.AppendLine("CONTEXT");
            sb.AppendLine("========================================");
            sb.AppendLine();

            foreach (var content in retrievalResult.Contents)
            {
                sb.Append(content.BuildContext());
            }

            if (retrievalResult.Metadata.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("========================================");
                sb.AppendLine("METADATA");
                sb.AppendLine("========================================");
                sb.AppendLine();

                foreach (var item in retrievalResult.Metadata)
                {
                    sb.AppendLine($"{item.Key}: {item.Value}");
                }
            }

            sb.AppendLine();
            sb.AppendLine("========================================");
            sb.AppendLine("USER QUERY");
            sb.AppendLine("========================================");
            sb.AppendLine($"Original Query   : {originalQuery}");
            sb.AppendLine($"Search Query     : {elaboratedQuery}");

            return sb.ToString();
        }
    }
}
