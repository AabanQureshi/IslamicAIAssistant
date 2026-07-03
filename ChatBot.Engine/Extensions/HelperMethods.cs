using ChatBot.Engine.Models.Enums;
using Microsoft.Extensions.AI;
using System;
using System.Collections.Generic;
using System.Text;

namespace ChatBot.Engine.Extensions
{
    public static class HelperMethods
    {
        public static string LanguageToCode(this QueryLanguage language)
            => language switch
            {
                QueryLanguage.English => "en",
                QueryLanguage.Urdu => "ur",
                QueryLanguage.Arabic => "ar",
                _ => "en"
            };

        public static ChatOptions GetChatOptions(QueryOperation operation)
        {
            return operation switch
            {
                QueryOperation.Greeting => new()
                {
                    MaxOutputTokens = 100,
                    Temperature = 0.2f, // range 0.0 - 1.0 , higher values = more random, lower values = more deterministic
                    TopP = 0.8f, // range 0.0 - 1.0 , higher values = more random, lower values = more deterministic
                    FrequencyPenalty = 0.0f,
                    PresencePenalty = 0.0f
                },

                QueryOperation.ExplainAyah => new()
                {
                    MaxOutputTokens = 400,
                    Temperature = 0.1f,
                    TopP = 0.8f,
                    FrequencyPenalty = 0.0f,
                    PresencePenalty = 0.0f
                },

                QueryOperation.ExplainHadith => new()
                {
                    MaxOutputTokens = 500,
                    Temperature = 0.1f,
                    TopP = 0.8f,
                    FrequencyPenalty = 0.0f,
                    PresencePenalty = 0.0f
                },

                QueryOperation.ExplainSurah => new()
                {
                    MaxOutputTokens = 1200,
                    Temperature = 0.1f,
                    TopP = 0.8f,
                    FrequencyPenalty = 0.0f,
                    PresencePenalty = 0.0f
                },

                QueryOperation.SearchQuran => new()
                {
                    MaxOutputTokens = 700,
                    Temperature = 0.1f,
                    TopP = 0.8f,
                    FrequencyPenalty = 0.0f,
                    PresencePenalty = 0.0f
                },

                QueryOperation.SearchHadith => new()
                {
                    MaxOutputTokens = 700,
                    Temperature = 0.1f,
                    TopP = 0.8f,
                    FrequencyPenalty = 0.0f,
                    PresencePenalty = 0.0f
                },

                QueryOperation.MetadataLookup => new()
                {
                    MaxOutputTokens = 200,
                    Temperature = 0.0f,
                    TopP = 0.5f,
                    FrequencyPenalty = 0.0f,
                    PresencePenalty = 0.0f
                },

                QueryOperation.TranslationLookup => new()
                {
                    MaxOutputTokens = 350,
                    Temperature = 0.0f,
                    TopP = 0.7f,
                    FrequencyPenalty = 0.0f,
                    PresencePenalty = 0.0f
                },

                QueryOperation.TafsirLookup => new()
                {
                    MaxOutputTokens = 600,
                    Temperature = 0.1f,
                    TopP = 0.8f,
                    FrequencyPenalty = 0.0f,
                    PresencePenalty = 0.0f,
                },

                _ => new()
                {
                    MaxOutputTokens = 600,
                    Temperature = 0.1f,
                    TopP = 0.8f,
                    FrequencyPenalty = 0.0f,
                    PresencePenalty = 0.0f
                }
            };
        }
    }
}