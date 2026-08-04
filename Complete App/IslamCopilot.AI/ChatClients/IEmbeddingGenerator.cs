namespace IslamCopilot.AI.ChatClients;

public interface IEmbeddingGenerator
{
    string? Model { get; }

    Task<float[]> EmbedPassageAsync(string text, CancellationToken cancellationToken = default);

    Task<IEnumerable<float[]>> EmbedPassageAsync(List<string> texts, CancellationToken cancellationToken = default);

    Task<float[]> EmbedQueryAsync(string text, CancellationToken cancellationToken = default);

    Task<IEnumerable<float[]>> EmbedQueryAsync(List<string> texts, CancellationToken cancellationToken = default);
}
