using Apocrifo.Tools.Evals;

using FluentAssertions;

using Microsoft.Extensions.AI;

using Xunit;

namespace Apocrifo.Tools.Evals.Tests;

public sealed class EvalCachingChatClientTests
{
    [Fact]
    public async Task GetResponseAsync_writes_and_reuses_the_cache()
    {
        using var directory = new TempDirectory();
        var inner = new CountingChatClient("respuesta del modelo");
        var options = Options("model-a");
        var messages = Messages("hola");

        var firstClient = new EvalCachingChatClient(
            () => inner,
            directory.Path,
            false,
            TimeSpan.Zero);
        var first = await firstClient.GetResponseAsync(
            messages,
            options,
            TestContext.Current.CancellationToken);

        first.Text.Should().Be("respuesta del modelo");
        inner.CallCount.Should().Be(1);
        Directory.EnumerateFiles(directory.Path).Should().ContainSingle();

        var secondClient = new EvalCachingChatClient(
            null,
            directory.Path,
            false,
            TimeSpan.Zero);
        var second = await secondClient.GetResponseAsync(
            messages,
            options,
            TestContext.Current.CancellationToken);

        second.Text.Should().Be("respuesta del modelo");
        second.Usage!.InputTokenCount.Should().Be(11);
        second.Usage.OutputTokenCount.Should().Be(7);
        inner.CallCount.Should().Be(1);
    }

    [Fact]
    public async Task GetResponseAsync_misses_when_the_model_changes()
    {
        using var directory = new TempDirectory();
        var inner = new CountingChatClient("respuesta");
        var firstClient = new EvalCachingChatClient(
            () => inner,
            directory.Path,
            false,
            TimeSpan.Zero);

        await firstClient.GetResponseAsync(
            Messages("hola"),
            Options("model-a"),
            TestContext.Current.CancellationToken);

        var secondClient = new EvalCachingChatClient(
            null,
            directory.Path,
            false,
            TimeSpan.Zero);
        var action = () => secondClient.GetResponseAsync(
            Messages("hola"),
            Options("model-b"),
            TestContext.Current.CancellationToken);

        await action.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("No cached response*");
        inner.CallCount.Should().Be(1);
    }

    [Fact]
    public async Task GetResponseAsync_refresh_calls_the_inner_client_again()
    {
        using var directory = new TempDirectory();
        var inner = new CountingChatClient("respuesta");
        var options = Options("model-a");
        var messages = Messages("hola");
        var client = new EvalCachingChatClient(
            () => inner,
            directory.Path,
            false,
            TimeSpan.Zero);
        await client.GetResponseAsync(messages, options, TestContext.Current.CancellationToken);

        var refreshClient = new EvalCachingChatClient(
            () => inner,
            directory.Path,
            true,
            TimeSpan.Zero);
        await refreshClient.GetResponseAsync(messages, options, TestContext.Current.CancellationToken);

        inner.CallCount.Should().Be(2);
    }

    [Fact]
    public void ComputeHash_is_stable_and_changes_with_model_or_prompt()
    {
        var messages = Messages("hola");
        var options = Options("model-a");

        var first = EvalCachingChatClient.ComputeHash(messages, options);
        var second = EvalCachingChatClient.ComputeHash(messages, options);
        var otherModel = EvalCachingChatClient.ComputeHash(messages, Options("model-b"));
        var otherPrompt = EvalCachingChatClient.ComputeHash(Messages("adiós"), options);

        first.Should().Be(second);
        first.Should().NotBe(otherModel);
        first.Should().NotBe(otherPrompt);
    }

    private static ChatOptions Options(string model)
    {
        return new ChatOptions
        {
            ModelId = model,
            Temperature = 0.3f,
            MaxOutputTokens = 1500
        };
    }

    private static ChatMessage[] Messages(string text)
    {
        return
        [
            new ChatMessage(ChatRole.System, "system"),
            new ChatMessage(ChatRole.User, text)
        ];
    }

    private sealed class CountingChatClient(string text) : IChatClient
    {
        public int CallCount { get; private set; }

        public Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            CallCount++;
            var response = new ChatResponse(new ChatMessage(ChatRole.Assistant, text))
            {
                ModelId = options?.ModelId ?? "unknown",
                Usage = new UsageDetails
                {
                    InputTokenCount = 11,
                    OutputTokenCount = 7
                }
            };
            return Task.FromResult(response);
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
            return null;
        }

        public void Dispose()
        {
        }
    }

    private sealed class TempDirectory : IDisposable
    {
        public TempDirectory()
        {
            Path = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(),
                $"apocrifo-evals-cache-{Guid.NewGuid():N}");
        }

        public string Path { get; }

        public void Dispose()
        {
            if (Directory.Exists(Path))
            {
                Directory.Delete(Path, recursive: true);
            }
        }
    }
}
