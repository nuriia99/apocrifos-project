using Apocrifo.Application.Contracts;
using Apocrifo.Domain;
using Apocrifo.Infrastructure.Impl.Ai;

using FluentAssertions;

using Microsoft.Extensions.AI;

using Xunit;

namespace Apocrifo.Infrastructure.Tests;

public sealed class ChatClientGameMasterTests
{
    [Fact]
    public async Task RespondAsync_deserializes_the_master_response()
    {
        const string json = """
            {"narration":"La puerta cede.","accepted":true,"rejectionReason":null,"stateChanges":[{"op":"inc","path":"stats.fatiga","value":1}],"citations":["canon:el-canon#tachones"]}
            """;
        var capture = new Capture();
        var master = new ChatClientGameMaster(new FakeChatClient(json, capture));

        var result = await master.RespondAsync(
            Request(),
            TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Narration.Should().Be("La puerta cede.");
        result.Value.Accepted.Should().BeTrue();
        result.Value.RejectionReason.Should().BeNull();
        result.Value.StateChanges.Should().ContainSingle();
        result.Value.StateChanges[0].Op.Should().Be("inc");
        result.Value.StateChanges[0].Path.Should().Be("stats.fatiga");
        result.Value.StateChanges[0].Value.GetInt32().Should().Be(1);
        result.Value.Citations.Should().Contain("canon:el-canon#tachones");
    }

    [Fact]
    public async Task RespondAsync_uses_structured_output_and_the_expected_options()
    {
        var capture = new Capture();
        var master = new ChatClientGameMaster(new FakeChatClient("{}", capture));

        await master.RespondAsync(
            Request(),
            TestContext.Current.CancellationToken);

        capture.Messages.Should().HaveCount(2);
        capture.Messages![0].Role.Should().Be(ChatRole.System);
        capture.Messages[1].Role.Should().Be(ChatRole.User);
        capture.Messages[1].Text.Should().Contain("intento abrir la puerta");

        capture.Options.Should().NotBeNull();
        capture.Options!.ResponseFormat.Should().NotBeNull();
        capture.Options.Temperature.Should().Be(0.3f);
        capture.Options.MaxOutputTokens.Should().Be(1500);
    }

    [Fact]
    public async Task RespondAsync_includes_the_retry_feedback_in_the_prompt()
    {
        var capture = new Capture();
        var master = new ChatClientGameMaster(new FakeChatClient("{}", capture));

        await master.RespondAsync(
            new MasterRequest(
                GameState.NewGame("acto1-01"),
                new Card(
                    "acto1-01",
                    1,
                    CardType.Scene,
                    "El tachón",
                    "La tinta aún brilla.",
                    [new Choice("a", "Leer el margen"), new Choice("b", "Salir")]),
                "intento abrir la puerta",
                "El path 'unknown.foo' no existe."),
            TestContext.Current.CancellationToken);

        capture.Messages![1].Text.Should().Contain("El path");
        capture.Messages[1].Text.Should().Contain("unknown.foo");
    }

    [Fact]
    public async Task RespondAsync_returns_empty_response()
    {
        var master = new ChatClientGameMaster(new FakeChatClient("", new Capture()));

        var result = await master.RespondAsync(
            Request(),
            TestContext.Current.CancellationToken);

        result.Error!.Code.Should().Be(ErrorCodes.MasterEmptyResponse);
    }

    [Fact]
    public async Task RespondAsync_returns_invalid_json()
    {
        var master = new ChatClientGameMaster(new FakeChatClient("not json", new Capture()));

        var result = await master.RespondAsync(
            Request(),
            TestContext.Current.CancellationToken);

        result.Error!.Code.Should().Be(ErrorCodes.MasterInvalidJson);
    }

    [Fact]
    public async Task RespondAsync_returns_unavailable_when_the_client_fails()
    {
        var master = new ChatClientGameMaster(
            new FakeChatClient(
                () => throw new HttpRequestException("down"),
                new Capture()));

        var result = await master.RespondAsync(
            Request(),
            TestContext.Current.CancellationToken);

        result.Error!.Code.Should().Be(ErrorCodes.MasterUnavailable);
    }

    private static MasterRequest Request()
    {
        return new MasterRequest(
            GameState.NewGame("acto1-01"),
            new Card(
                "acto1-01",
                1,
                CardType.Scene,
                "El tachón",
                "La tinta aún brilla.",
                [new Choice("a", "Leer el margen"), new Choice("b", "Salir")]),
            "intento abrir la puerta");
    }

    private sealed class FakeChatClient : IChatClient
    {
        private readonly Func<string> _text;
        private readonly Capture _capture;

        public FakeChatClient(string text, Capture capture)
            : this(() => text, capture)
        {
        }

        public FakeChatClient(Func<string> text, Capture capture)
        {
            _text = text;
            _capture = capture;
        }

        public Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            _capture.Messages = messages.ToArray();
            _capture.Options = options;

            var response = new ChatResponse(
                new ChatMessage(ChatRole.Assistant, _text()));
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

    private sealed class Capture
    {
        public IReadOnlyList<ChatMessage>? Messages { get; set; }

        public ChatOptions? Options { get; set; }
    }
}
