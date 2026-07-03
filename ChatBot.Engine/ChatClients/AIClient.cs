using Microsoft.Extensions.Configuration;
using Npgsql.Internal;
using OpenAI;
using System;
using System.ClientModel;
using System.Collections.Generic;
using System.Security.Cryptography.X509Certificates;

namespace ChatBot.Engine.ChatClients
{
    public abstract class AIClient
    {
        protected OpenAIClient openAIClient;
        protected AIClient(IConfiguration configuration)
        {
            openAIClient = new OpenAIClient(
                new ApiKeyCredential(configuration.GetValue<string>("NvidiaAI:ApiKey")),
                new OpenAIClientOptions { Endpoint = new Uri(configuration.GetValue<string>("NvidiaAI:BaseUrl")) }
                );
        }


    }
}
