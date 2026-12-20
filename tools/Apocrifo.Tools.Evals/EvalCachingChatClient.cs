using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using Microsoft.Extensions.AI;

namespace Apocrifo.Tools.Evals;

internal sealed record CachedChatResponse(
    string ModelId,
    string Text,
    long InputTokens,
    long OutputTokens);

internal sealed class EvalCachingChatClient(
    Func<IChatClient>? innerFactory,
    string cacheDirectory,
    bool refresh,
    TimeSpan liveRequestDelay) : IChatClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private IChatClient? _inner;

    public async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(messages);

        var messageList = messages.ToList();
        var hash = ComputeHash(messageList, options);
        var path = Path.Combine(cacheDirectory, $"{hash}.json");

        if (!refresh && File.Exists(path))
        {
            return await ReadAsync(path, cancellationToken);
        }

        if (innerFactory is null)
        {
            throw new InvalidOperationException(
                $"No cached response for prompt '{hash}' in '{cacheDirectory}'. "
                + "Set Ai__Endpoint and Ai__ApiKey to generate it.");
        }

        _inner ??= innerFactory();
        var response = await _inner.GetResponseAsync(messageList, options, cancellationToken);
        await WriteAsync(path, response, cancellationToken);

        if (liveRequestDelay > TimeSpan.Zero)
        {
            await Task.Delay(liveRequestDelay, cancellationToken);
        }

        return response;
    }

    public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException();
    }

    public object? GetService(Type serviceType, object? serviceKey = null)
    {
        return _inner?.GetService(serviceType, serviceKey);
    }

    public void Dispose()
    {
        _inner?.Dispose();
    }

    internal static string ComputeHash(
        IReadOnlyList<ChatMessage> messages,
        ChatOptions? options)
    {
        var payload = JsonSerializer.Serialize(
            new
            {
                model = options?.ModelId,
                temperature = options?.Temperature,
                maxOutputTokens = options?.MaxOutputTokens,
                messages = messages
                    .Select(message => new { role = message.Role.Value, text = message.Text })
                    .ToArray()
            },
            JsonOptions);

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(payload)))
            .ToLowerInvariant();
    }

    private static async Task<ChatResponse> ReadAsync(
        string path,
        CancellationToken cancellationToken)
    {
        CachedChatResponse? cached;
        await using (var stream = File.OpenRead(path))
        {
            cached = await JsonSerializer.DeserializeAsync<CachedChatResponse>(
                stream,
                JsonOptions,
                cancellationToken);
        }

        if (cached is null)
        {
            throw new InvalidOperationException($"Cached response '{path}' is empty.");
        }

        return CreateResponse(cached.Text, cached.ModelId, cached.InputTokens, cached.OutputTokens);
    }

    private async Task WriteAsync(
        string path,
        ChatResponse response,
        CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(cacheDirectory);
        var entry = new CachedChatResponse(
            response.ModelId ?? "unknown",
            response.Text ?? string.Empty,
            response.Usage?.InputTokenCount ?? 0,
            response.Usage?.OutputTokenCount ?? 0);
        var json = JsonSerializer.Serialize(entry, JsonOptions);
        await File.WriteAllTextAsync(path, json, cancellationToken);
    }

    private static ChatResponse CreateResponse(
        string text,
        string modelId,
        long inputTokens,
        long outputTokens)
    {
        return new ChatResponse(new ChatMessage(ChatRole.Assistant, text))
        {
            ModelId = modelId,
            Usage = new UsageDetails
            {
                InputTokenCount = inputTokens,
                OutputTokenCount = outputTokens
            }
        };
    }
}
