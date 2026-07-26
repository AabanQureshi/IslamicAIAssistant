using ChatBot.Engine.Builder;
using ChatBot.Engine.ChatClients;
using ChatBot.Engine.Configuration;
using ChatBot.Engine.Data;
using ChatBot.Engine.Ingestion;
using ChatBot.Engine.Models;
using ChatBot.Engine.Models.Enums;
using ChatBot.Engine.Planner;
using ChatBot.Engine.Retrieval;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Npgsql;
using Pgvector;
using Pgvector.EntityFrameworkCore;
using System.ClientModel.Primitives;
using System.Diagnostics;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;
Console.OutputEncoding = System.Text.Encoding.UTF8;
var config = new ConfigurationBuilder()
            .AddJsonFile("appsettings.json")
            .Build();
var localAiConfig = config
                    .GetSection("NvidiaAI")
                    //.GetSection("LocalAI")
                    .Get<AIConfig>()!;
var NvidiaAiConfig = config
                    .GetSection("NvidiaAI")
                    .Get<AIConfig>()!;

#region DB INSTANCIATION AND CONFIGURATION
var dataSourceBuilder = new NpgsqlDataSourceBuilder(
    config.GetValue<string>("ConnectionStrings:IslamicDb"));

dataSourceBuilder.UseVector();

await using var dataSource = dataSourceBuilder.Build();

var options = new DbContextOptionsBuilder<IslamicDbContext>()
    .UseNpgsql(dataSource)
    .Options;
IslamicDbContext islamicDbContext = new(options);
#endregion

#region CONFIGURATION OF SERVICES
QueryUnderstandingEngine queryUnderstandingEngine = new(localAiConfig);
Repository repository = new(islamicDbContext);
ContextBuilder contextBuilder = new();
EmbeddingGenerator embeddingGenerator = new(NvidiaAiConfig);
RetirevalService retirevalService = new(islamicDbContext, embeddingGenerator);
RerankingService rerankingService = new(localAiConfig);
Planner planner = new(repository, contextBuilder, retirevalService, rerankingService);
ChatClient chatClient = new(localAiConfig);
IngestionService ingestionService = new IngestionService(islamicDbContext, embeddingGenerator);
#endregion
#region INGESTION EMBEDDINGS
//List<EmbeddingSourceType> embeddingSourceTypes =
//    [
//        EmbeddingSourceType.Ayah,
//        //EmbeddingSourceType.Hadith,
//        //EmbeddingSourceType.HadithBook,
//        //EmbeddingSourceType.Surah,
//        //EmbeddingSourceType.Scholar,
//        //EmbeddingSourceType.HadithChapter,
//        //EmbeddingSourceType.Tafsir
//    ];
//await ingestionService.RunAsync(embeddingSourceTypes, CancellationToken.None).ConfigureAwait(false);
#endregion
#region SAMPLE QUERIES

List<string> sampleQueries =
[
    // ---------------------------
    // Reference
    // ---------------------------
    //"Explain Surah Al-Fatiha.",
    //"Explain Surah Al-Baqarah verse 255.",
    //"Explain Hadith 1 from Sahih al-Bukhari.",
    //"Explain the Book of Revelation from Sahih al-Bukhari.",

    //// ---------------------------
    //// Metadata
    //// ---------------------------
    //"Which Juz is Surah Al-Baqarah verse 255 in?",
    //"Which Manzil is Surah Yasin verse 12 in?",
    //"Which Ruku is Surah Aal-e-Imran verse 190 in?",
    //"Which Hizb Quarter is Surah Al-Kahf verse 50 in?",
    //"Does Surah As-Sajdah verse 15 contain a Sajdah?",
    //"Where does Juz 5 begin?",
    //"Where does Manzil 3 begin?",
    //"Where does Ruku 12 begin?",
    //"Where does Hizb Quarter 8 begin?",

    //// ---------------------------
    //// Semantic
    //// ---------------------------
    //"What does the Quran say about patience?",
    //"What does Islam teach about honesty?",
    //"Show me verses about charity.",
    //"Show me hadiths about kindness.",
    //"What do the Quran and Hadith say about parents?",
    //"What does the Quran say about forgiveness?",
    //"Find verses about prayer.",
    //"Find authentic hadiths about fasting.",
    //"What does Islam say about marriage?",
    //"Explain the concept of Tawakkul.",
    //"Explain the meaning of Taqwa.",
    //"What does the Quran teach about hypocrisy?",

    //// ---------------------------
    //// Hybrid
    //// ---------------------------
    //"Explain Ayatul Kursi and tell me which Juz it belongs to.",
    //"Explain Surah Al-Asr and provide authentic hadiths related to it.",
    //"Explain the Islamic concept of patience using Quran and Hadith.",
    //"Show me all verses in Juz 30 about Paradise.",
    //"Explain Surah Al-Kafirun and summarize its main message.",
    //"Explain Hadith 1 from Sahih Muslim and compare it with related Quran verses.",

    //// ---------------------------
    //// Search
    //// ---------------------------
    //"Show hadith narrated by Abu Hurairah.",
    //"Show hadiths collected by Imam Muslim.",
    //"Show all hadiths from Sahih al-Bukhari.",
    //"Show hadiths from the Book of Prayer.",
    //"Find hadiths about Zakat.",
    "Find verses mentioning Musa.",
    //"Find verses mentioning Maryam.",
    //"Find verses mentioning Isa.",
    //"Find hadiths mentioning intention.",

    //// ---------------------------
    //// Lookup
    //// ---------------------------
    //"Show Surah Al-Mulk.",
    //"Show Surah Al-Kahf verse 10.",
    //"Show Hadith 1907 from Sahih Muslim.",
    //"Show the Book of Fasting from Sahih al-Bukhari.",
    //"Open Surah Yasin.",
    //"Open Surah Ar-Rahman.",
    //"Open Hadith 5 from Sahih Muslim.",

    //// ---------------------------
    //// Counting
    //// ---------------------------
    //"How many verses are in Surah Maryam?",
    //"How many verses are in Surah Al-Baqarah?",
    //"How many hadiths are in Sahih Muslim?",
    //"How many chapters are in Sahih al-Bukhari?",
    //"How many Juz are in the Quran?",
    //"How many Manzils are there in the Quran?",
    //"How many Rukus are there in the Quran?",

    //// ---------------------------
    //// Compare
    //// ---------------------------
    //"Compare Surah Al-Falaq and Surah An-Nas.",
    //"Compare Surah Al-Baqarah and Surah Aal-e-Imran.",
    //"Compare Hadith 1 and Hadith 2 from Sahih Muslim.",
    //"Compare Ayatul Kursi with the last two verses of Surah Al-Baqarah.",
    //"Compare Quran and Hadith on charity.",

    //// ---------------------------
    //// Random
    //// ---------------------------
    //"Give me a random Quran verse.",
    //"Give me a random authentic hadith.",
    //"Recommend a verse to read today.",
    //"Recommend an authentic hadith about gratitude.",

    //// ---------------------------
    //// Difficult / Natural Language
    //// ---------------------------
    //"Surah 3 ma kitni ayaat hain?",
    //"Surah Al-Baqarah ko smjao, roman urdu ma smjao",
    //"Ayatul Kursi kis juz mein hai?",
    //"Bukhari ki pehli hadith dikhao.",
    //"Namaz ke mutaliq Quran kya kehta hai?",
    //"Roza ke bare mein authentic hadith batao.",
    //"Tell me about patience in Islam.",
    //"I want Quran verses about depression.",
    //"Which Surah talks about Prophet Yusuf?",
    //"Where is the story of Musa in the Quran?",
    //"Show me verses revealed in Madinah.",
    //"Which Surah was revealed first?",
    //"What is the longest Surah in the Quran?",
    //"What is the shortest Surah in the Quran?"
];
await main();


#endregion
//foreach (var sampleQuery in sampleQueries)
//{
//    Console.WriteLine(sampleQuery);
//    var queryVector = await embeddingGenerator.EmbedQueryAsync(sampleQuery)
//                .ConfigureAwait(false);

//    var vector = new Pgvector.Vector(queryVector);
//    var results = await islamicDbContext.Embeddings
//        .Where(x => x.Sourcetype == EmbeddingSourceType.Ayah.ToString())
//        .OrderBy(x => x.Vector.CosineDistance(vector))
//        .Select(x => new
//        {
//            x.Sourceid,
//            x.Content,
//            Distance = x.Vector.CosineDistance(vector)
//        })
//        .Take(9)
//        .ToListAsync();
//    foreach (var item in results)
//    {
//        Console.WriteLine($"{item.Sourceid} | {item.Distance:F4} | {new string(item.Content.Take(50).ToArray())}");
//    }
//}
//Stopwatch sw = new();
//sw.Start();
//await chatClient.GenerateStreamingResponseAsync("Hello",QueryOperation.Greeting,Console.OpenStandardError(),CancellationToken.None);
////await queryUnderstandingEngine.UnderstandQueryAsync("Hello",CancellationToken.None);
//sw.Stop();
//Console.WriteLine($"Time {sw.Elapsed.TotalSeconds} secs");

async Task main()
{
    Console.Write("User Query: ");
    QueryUnderstandingResult result = new();
    foreach (var query in sampleQueries)
    {
        Console.WriteLine(query);
        Console.WriteLine();

        Console.WriteLine("QueryUnderstandingEngine is Interpreting the User Query /n");
        Console.WriteLine();
        result = await queryUnderstandingEngine.UnderstandQueryAsync(query, CancellationToken.None);
        Console.WriteLine($"Result: Elaborated Query: {result.Retrieval.ElaboratedQuery}");
        Console.WriteLine();
        Console.WriteLine("Planner is Planning the Workflow based on the Query Understanding Result /n");
        Console.WriteLine();
        var context = await planner.ExecutePlanAsync(result, CancellationToken.None);
        Console.WriteLine("Planner Planned the Workflow and Executed.......");
        Console.WriteLine("ContextBuilder, Built the Context:");
        Console.WriteLine();
        Console.WriteLine(context);
        Console.WriteLine();
        Console.WriteLine("Giving Context To Chat Client........");
        Console.WriteLine();
        await chatClient.GenerateStreamingResponseAsync(context, result.Operation, Console.OpenStandardOutput(), CancellationToken.None);
        Console.WriteLine();
        Console.WriteLine();
        Console.WriteLine();
        Console.WriteLine();
    }
}