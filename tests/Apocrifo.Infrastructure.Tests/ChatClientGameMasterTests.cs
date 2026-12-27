using System.ClientModel;
using System.ClientModel.Primitives;
using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.Json;

using Apocrifo.Application.Contracts;
using Apocrifo.Domain;
using Apocrifo.Infrastructure.Impl.Ai;

using FluentAssertions;

using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;

using OpenAI;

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
        var master = CreateMaster(new FakeChatClient(json, capture));

        var call = await master.RespondAsync(
            Request(),
            TestContext.Current.CancellationToken);

        call.Response.IsSuccess.Should().BeTrue();
        call.Response.Value!.Narration.Should().Be("La puerta cede.");
        call.Response.Value.Accepted.Should().BeTrue();
        call.Response.Value.RejectionReason.Should().BeNull();
        call.Response.Value.StateChanges.Should().ContainSingle();
        call.Response.Value.StateChanges[0].Op.Should().Be("inc");
        call.Response.Value.StateChanges[0].Path.Should().Be("stats.fatiga");
        call.Response.Value.StateChanges[0].Value.GetInt32().Should().Be(1);
        call.Response.Value.Citations.Should().Contain("canon:el-canon#tachones");
        call.Model.Should().Be("test-model");
        call.RawResponse.Should().Contain("La puerta cede.");
    }

    [Fact]
    public async Task RespondAsync_uses_structured_output_and_the_expected_options()
    {
        var capture = new Capture();
        var master = CreateMaster(new FakeChatClient("{}", capture));

        await master.RespondAsync(
            Request(),
            TestContext.Current.CancellationToken);

        capture.Messages.Should().HaveCount(2);
        capture.Messages![0].Role.Should().Be(ChatRole.System);
        capture.Messages[1].Role.Should().Be(ChatRole.User);
        capture.Messages[1].Text.Should().Contain("intento abrir la puerta");

        capture.Options.Should().NotBeNull();
        capture.Options!.ModelId.Should().Be("test-model");
        capture.Options.ResponseFormat.Should().NotBeNull();
        capture.Options.Temperature.Should().Be(0.3f);
        capture.Options.MaxOutputTokens.Should().Be(1500);
    }

    [Fact]
    public async Task RespondAsync_omits_choice_context_from_the_prompt()
    {
        var capture = new Capture();
        var master = CreateMaster(new FakeChatClient("{}", capture));
        var card = Request().Card with
        {
            Choices =
            [
                new Choice("a", "Leer el margen", Context: "Contexto privado de la interfaz."),
                new Choice("b", "Salir")
            ]
        };

        await master.RespondAsync(
            Request() with { Card = card },
            TestContext.Current.CancellationToken);

        capture.Messages![1].Text.Should()
            .NotContain("Contexto privado de la interfaz.")
            .And.NotContain("\"context\"");
    }

    [Fact]
    public async Task RespondAsync_emits_gen_ai_activity()
    {
        const string json = """
            {"narration":"ok","accepted":false,"rejectionReason":null,"stateChanges":[],"citations":[]}
            """;
        var activities = new List<Activity>();
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == ChatClientGameMaster.ActivitySourceName,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) =>
                ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = activities.Add
        };
        ActivitySource.AddActivityListener(listener);

        var usage = new UsageDetails
        {
            InputTokenCount = 10,
            OutputTokenCount = 20
        };
        var inner = new FakeChatClient(json, new Capture(), usage);
        var instrumented = inner.AsBuilder()
            .UseOpenTelemetry(sourceName: ChatClientGameMaster.ActivitySourceName)
            .Build();
        var master = new ChatClientGameMaster(
            new GameMasterClients(instrumented),
            Options.Create(new AiOptions { Model = "test-model" }),
            TimeProvider.System);

        await master.RespondAsync(
            Request(),
            TestContext.Current.CancellationToken);

        activities.Should().ContainSingle();
        var activity = activities[0];
        activity.GetTagItem("gen_ai.operation.name").Should().Be("chat");
        activity.GetTagItem("gen_ai.request.model").Should().Be("test-model");
        Convert.ToInt64(activity.GetTagItem("gen_ai.usage.input_tokens")).Should().Be(10);
        Convert.ToInt64(activity.GetTagItem("gen_ai.usage.output_tokens")).Should().Be(20);
    }

    [Fact]
    public async Task RespondAsync_includes_canon_excerpts_in_the_prompt()
    {
        var capture = new Capture();
        var master = CreateMaster(new FakeChatClient("{}", capture));

        await master.RespondAsync(
            Request() with
            {
                CanonExcerpts =
                [
                    new CanonExcerpt(
                        "canon:vespera#los-tachones",
                        "Los tachones",
                        "Un tachón borra una parte del mundo.")
                ]
            },
            TestContext.Current.CancellationToken);

        capture.Messages![0].Text.Should().Contain("citations solo con los citation exactos");
        using var prompt = JsonDocument.Parse(capture.Messages[1].Text!);
        var canon = prompt.RootElement.GetProperty("canon");
        canon.GetArrayLength().Should().Be(1);
        canon[0].GetProperty("citation").GetString().Should().Be("canon:vespera#los-tachones");
        canon[0].GetProperty("content").GetString().Should().Be("Un tachón borra una parte del mundo.");
    }

    [Fact]
    public async Task RespondAsync_includes_the_retry_feedback_in_the_prompt()
    {
        var capture = new Capture();
        var master = CreateMaster(new FakeChatClient("{}", capture));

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
        var master = CreateMaster(new FakeChatClient("", new Capture()));

        var call = await master.RespondAsync(
            Request(),
            TestContext.Current.CancellationToken);

        call.Response.Error!.Code.Should().Be(ErrorCodes.MasterEmptyResponse);
        call.Model.Should().Be("test-model");
        call.RawResponse.Should().BeEmpty();
    }

    [Fact]
    public async Task RespondAsync_returns_invalid_json()
    {
        var master = CreateMaster(new FakeChatClient("not json", new Capture()));

        var call = await master.RespondAsync(
            Request(),
            TestContext.Current.CancellationToken);

        call.Response.Error!.Code.Should().Be(ErrorCodes.MasterInvalidJson);
        call.RawResponse.Should().Be("not json");
    }

    [Fact]
    public async Task RespondAsync_returns_unavailable_when_the_client_fails()
    {
        var master = CreateMaster(new FakeChatClient(
            () => throw new HttpRequestException("down"),
            new Capture()));

        var call = await master.RespondAsync(
            Request(),
            TestContext.Current.CancellationToken);

        call.Response.Error!.Code.Should().Be(ErrorCodes.MasterUnavailable);
        call.RawResponse.Should().BeEmpty();
        call.InputTokens.Should().Be(0);
        call.OutputTokens.Should().Be(0);
        call.CostUsd.Should().Be(0m);
        call.Latency.Should().BeGreaterThanOrEqualTo(TimeSpan.Zero);
    }

    [Fact]
    public async Task RespondAsync_reports_free_quota_exhausted_and_pauses_further_calls()
    {
        var timeProvider = new FakeTimeProvider(
            new DateTimeOffset(2026, 12, 20, 18, 0, 0, TimeSpan.Zero));
        var handler = new QuotaHandler();
        using var httpClient = new HttpClient(handler);
        var client = new OpenAIClient(
            new ApiKeyCredential("test-key"),
            new OpenAIClientOptions
            {
                Endpoint = new Uri("https://example.test"),
                Transport = new HttpClientPipelineTransport(httpClient),
                RetryPolicy = new NoRetryPolicy()
            });
        var master = CreateMaster(
            client.GetChatClient("test-model").AsIChatClient(),
            timeProvider);

        var first = await master.RespondAsync(
            Request(),
            TestContext.Current.CancellationToken);

        first.Response.Error!.Code.Should().Be(ErrorCodes.MasterQuotaExhausted);
        first.Response.Error.Message.Should().Be(ChatClientGameMaster.QuotaExhaustedMessage);
        handler.RequestCount.Should().Be(1);

        var duringCooldown = await master.RespondAsync(
            Request(),
            TestContext.Current.CancellationToken);

        duringCooldown.Response.Error!.Code.Should().Be(ErrorCodes.MasterQuotaExhausted);
        duringCooldown.Latency.Should().Be(TimeSpan.Zero);
        handler.RequestCount.Should().Be(1);

        timeProvider.Advance(ChatClientGameMaster.QuotaCooldown + TimeSpan.FromSeconds(1));

        var afterCooldown = await master.RespondAsync(
            Request(),
            TestContext.Current.CancellationToken);

        afterCooldown.Response.Error!.Code.Should().Be(ErrorCodes.MasterQuotaExhausted);
        handler.RequestCount.Should().Be(2);
    }

    [Fact]
    public async Task RespondAsync_reports_usage_and_cost()
    {
        const string json = """
            {"narration":"ok","accepted":false,"rejectionReason":null,"stateChanges":[],"citations":[]}
            """;
        var usage = new UsageDetails
        {
            InputTokenCount = 1_000_000,
            OutputTokenCount = 500_000
        };
        var master = CreateMaster(new FakeChatClient(json, new Capture(), usage));

        var call = await master.RespondAsync(
            Request(),
            TestContext.Current.CancellationToken);

        call.InputTokens.Should().Be(1_000_000);
        call.OutputTokens.Should().Be(500_000);
        call.CostUsd.Should().Be(2m);
        call.Latency.Should().BeGreaterThanOrEqualTo(TimeSpan.Zero);
    }

    [Fact]
    public async Task RespondAsync_uses_fallback_when_primary_quota_is_exhausted()
    {
        const string json = """
            {"narration":"Desde la reserva.","accepted":true,"rejectionReason":null,"stateChanges":[],"citations":[]}
            """;
        var timeProvider = new FakeTimeProvider(
            new DateTimeOffset(2026, 12, 20, 18, 0, 0, TimeSpan.Zero));
        var handler = new QuotaHandler();
        using var httpClient = new HttpClient(handler);
        var capture = new Capture();
        var usage = new UsageDetails
        {
            InputTokenCount = 1_000_000,
            OutputTokenCount = 500_000
        };
        var fallback = new FakeChatClient(json, capture, usage);
        var master = CreateMaster(
            CreateOpenAiChatClient(httpClient, "test-model"),
            timeProvider,
            fallback);

        var call = await master.RespondAsync(
            Request(),
            TestContext.Current.CancellationToken);

        call.Response.IsSuccess.Should().BeTrue();
        call.Response.Value!.Narration.Should().Be("Desde la reserva.");
        call.Model.Should().Be("fallback-model");
        call.CostUsd.Should().Be(20m);
        capture.Options!.ModelId.Should().Be("fallback-model");
        handler.RequestCount.Should().Be(1);
    }

    [Fact]
    public async Task RespondAsync_routes_to_fallback_until_primary_cooldown_expires()
    {
        const string json = """
            {"narration":"ok","accepted":true,"rejectionReason":null,"stateChanges":[],"citations":[]}
            """;
        var timeProvider = new FakeTimeProvider(
            new DateTimeOffset(2026, 12, 20, 18, 0, 0, TimeSpan.Zero));
        var handler = new QuotaHandler();
        using var httpClient = new HttpClient(handler);
        var fallbackCalls = 0;
        var fallback = new FakeChatClient(
            () =>
            {
                fallbackCalls++;
                return json;
            },
            new Capture());
        var master = CreateMaster(
            CreateOpenAiChatClient(httpClient, "test-model"),
            timeProvider,
            fallback);

        var first = await master.RespondAsync(Request(), TestContext.Current.CancellationToken);
        var duringCooldown = await master.RespondAsync(Request(), TestContext.Current.CancellationToken);

        first.Response.IsSuccess.Should().BeTrue();
        duringCooldown.Response.IsSuccess.Should().BeTrue();
        handler.RequestCount.Should().Be(1);
        fallbackCalls.Should().Be(2);

        timeProvider.Advance(ChatClientGameMaster.QuotaCooldown + TimeSpan.FromSeconds(1));

        var afterCooldown = await master.RespondAsync(Request(), TestContext.Current.CancellationToken);

        afterCooldown.Response.IsSuccess.Should().BeTrue();
        handler.RequestCount.Should().Be(2);
        fallbackCalls.Should().Be(3);
    }

    [Fact]
    public async Task RespondAsync_reports_quota_exhausted_when_primary_and_fallback_are_exhausted()
    {
        var timeProvider = new FakeTimeProvider(
            new DateTimeOffset(2026, 12, 20, 18, 0, 0, TimeSpan.Zero));
        var primaryHandler = new QuotaHandler();
        var fallbackHandler = new QuotaHandler();
        using var primaryHttp = new HttpClient(primaryHandler);
        using var fallbackHttp = new HttpClient(fallbackHandler);
        var master = CreateMaster(
            CreateOpenAiChatClient(primaryHttp, "test-model"),
            timeProvider,
            CreateOpenAiChatClient(fallbackHttp, "fallback-model"));

        var first = await master.RespondAsync(Request(), TestContext.Current.CancellationToken);
        var duringCooldown = await master.RespondAsync(Request(), TestContext.Current.CancellationToken);

        first.Response.Error!.Code.Should().Be(ErrorCodes.MasterQuotaExhausted);
        first.Model.Should().Be("fallback-model");
        primaryHandler.RequestCount.Should().Be(1);
        fallbackHandler.RequestCount.Should().Be(1);

        duringCooldown.Response.Error!.Code.Should().Be(ErrorCodes.MasterQuotaExhausted);
        duringCooldown.Latency.Should().Be(TimeSpan.Zero);
        primaryHandler.RequestCount.Should().Be(1);
        fallbackHandler.RequestCount.Should().Be(1);
    }

    [Fact]
    public async Task RespondAsync_does_not_use_fallback_for_non_quota_errors()
    {
        var fallbackCalls = 0;
        var fallback = new FakeChatClient(
            () =>
            {
                fallbackCalls++;
                return "{}";
            },
            new Capture());
        var master = CreateMaster(
            new FakeChatClient(
                () => throw new HttpRequestException("down"),
                new Capture()),
            fallbackClient: fallback);

        var call = await master.RespondAsync(Request(), TestContext.Current.CancellationToken);

        call.Response.Error!.Code.Should().Be(ErrorCodes.MasterUnavailable);
        fallbackCalls.Should().Be(0);
    }

    private static IChatClient CreateOpenAiChatClient(HttpClient httpClient, string model)
    {
        var client = new OpenAIClient(
            new ApiKeyCredential("test-key"),
            new OpenAIClientOptions
            {
                Endpoint = new Uri("https://example.test"),
                Transport = new HttpClientPipelineTransport(httpClient),
                RetryPolicy = new NoRetryPolicy()
            });

        return client.GetChatClient(model).AsIChatClient();
    }

    private static ChatClientGameMaster CreateMaster(
        IChatClient chatClient,
        TimeProvider? timeProvider = null,
        IChatClient? fallbackClient = null)
    {
        return new ChatClientGameMaster(
            new GameMasterClients(chatClient, fallbackClient),
            Options.Create(new AiOptions
            {
                Model = "test-model",
                InputCostPerMillionTokens = 1m,
                OutputCostPerMillionTokens = 2m,
                Fallback = fallbackClient is null
                    ? null
                    : new AiFallbackOptions
                    {
                        Endpoint = "https://fallback.example.test",
                        Model = "fallback-model",
                        ApiKey = "fallback-key",
                        InputCostPerMillionTokens = 10m,
                        OutputCostPerMillionTokens = 20m
                    }
            }),
            timeProvider ?? TimeProvider.System);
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
        private readonly UsageDetails? _usage;

        public FakeChatClient(string text, Capture capture, UsageDetails? usage = null)
            : this(() => text, capture, usage)
        {
        }

        public FakeChatClient(Func<string> text, Capture capture, UsageDetails? usage = null)
        {
            _text = text;
            _capture = capture;
            _usage = usage;
        }

        public Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            _capture.Messages = messages.ToArray();
            _capture.Options = options;

            var response = new ChatResponse(
                new ChatMessage(ChatRole.Assistant, _text()))
            {
                Usage = _usage,
                ModelId = "test-model"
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

    private sealed class Capture
    {
        public IReadOnlyList<ChatMessage>? Messages { get; set; }

        public ChatOptions? Options { get; set; }
    }

    private sealed class QuotaHandler : HttpMessageHandler
    {
        public int RequestCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestCount++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.TooManyRequests)
            {
                Content = new StringContent(
                    """{"error":{"message":"Quota exceeded","type":"insufficient_quota"}}""",
                    Encoding.UTF8,
                    "application/json")
            });
        }
    }

    private sealed class NoRetryPolicy : PipelinePolicy
    {
        public override void Process(
            PipelineMessage message,
            IReadOnlyList<PipelinePolicy> pipeline,
            int currentIndex)
        {
            ProcessNext(message, pipeline, currentIndex);
        }

        public override ValueTask ProcessAsync(
            PipelineMessage message,
            IReadOnlyList<PipelinePolicy> pipeline,
            int currentIndex)
        {
            return ProcessNextAsync(message, pipeline, currentIndex);
        }
    }

    private sealed class FakeTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset UtcNow { get; private set; } = now;

        public override DateTimeOffset GetUtcNow()
        {
            return UtcNow;
        }

        public void Advance(TimeSpan delta)
        {
            UtcNow = UtcNow.Add(delta);
        }
    }
}
