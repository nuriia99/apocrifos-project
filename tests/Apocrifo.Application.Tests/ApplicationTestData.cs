using System.Text.Json;

using Apocrifo.Application.Contracts;
using Apocrifo.Domain;
using Apocrifo.Domain.RepositoryContracts;
using Apocrifo.XCutting;

namespace Apocrifo.Application.Tests;

internal static class ApplicationTestData
{
    public static GameState State(string scene = "acto1-01")
    {
        return GameState.NewGame(scene);
    }

    public static StateChange Change(string op, string path, object? value)
    {
        return new StateChange(op, path, JsonSerializer.SerializeToElement(value));
    }

    public static Choice Choice(
        string id,
        string? requires = null,
        params StateChange[] effects)
    {
        return new Choice(id, $"Choice {id}", requires, effects);
    }

    public static Card ValidCard()
    {
        return new Card(
            "acto1-01",
            1,
            CardType.Scene,
            "Title",
            "Body",
            [
                Choice(
                    "a",
                    effects: [Change(StateChange.Set, "scene", "acto1-02")]),
                Choice("b")
            ]);
    }

    public static Card NextCard()
    {
        return new Card(
            "acto1-02",
            1,
            CardType.Scene,
            "Next",
            "Next body",
            [Choice("a"), Choice("b")]);
    }

    public static Card InvalidCard()
    {
        return new Card(
            "acto1-01",
            1,
            CardType.Scene,
            "Title",
            "Body",
            [Choice("a")]);
    }
}

internal sealed class FakeSessionTokenService : ISessionTokenService
{
    public const string Token = "test-session-token";

    public string CreateToken()
    {
        return Token;
    }

    public string HashToken(string token)
    {
        return $"hash:{token}";
    }
}

internal sealed class FakeGameMaster : IGameMaster
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly Queue<OperationResult<MasterResponse>> _responses = new();

    public List<MasterRequest> Requests { get; } = [];

    public void Enqueue(OperationResult<MasterResponse> response)
    {
        _responses.Enqueue(response);
    }

    public Task<MasterCall> RespondAsync(
        MasterRequest request,
        CancellationToken cancellationToken = default)
    {
        Requests.Add(request);
        var result = _responses.Dequeue();
        var rawResponse = result.IsSuccess
            ? JsonSerializer.Serialize(result.Value, JsonOptions)
            : string.Empty;

        return Task.FromResult(new MasterCall(
            result,
            "fake-model",
            rawResponse,
            InputTokens: 10,
            OutputTokens: 20,
            Latency: TimeSpan.FromMilliseconds(5),
            CostUsd: 0.01m));
    }
}

internal sealed class FakeActionLogRepository : IActionLogRepository
{
    public List<ActionLogEntry> Entries { get; } = [];

    public bool Fail { get; set; }

    public bool Throw { get; set; }

    public Task<OperationResult> AddAsync(
        ActionLogEntry entry,
        CancellationToken cancellationToken = default)
    {
        if (Throw)
        {
            throw new InvalidOperationException("The action log is unavailable.");
        }

        if (Fail)
        {
            return Task.FromResult(OperationResult.Failure(
                "action_log_failed",
                "The action log is unavailable."));
        }

        Entries.Add(entry);
        return Task.FromResult(OperationResult.Success());
    }
}

internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow()
    {
        return now;
    }
}

internal sealed class FakeCanonSearcher : ICanonSearcher
{
    private readonly Queue<OperationResult<IReadOnlyList<CanonSearchHit>>> _results = new();

    public List<string> Queries { get; } = [];

    public bool Throw { get; set; }

    public void Enqueue(OperationResult<IReadOnlyList<CanonSearchHit>> result)
    {
        _results.Enqueue(result);
    }

    public Task<OperationResult<IReadOnlyList<CanonSearchHit>>> SearchAsync(
        string query,
        int maxResults,
        CancellationToken cancellationToken = default)
    {
        Queries.Add(query);
        if (Throw)
        {
            throw new InvalidOperationException("The canon search is unavailable.");
        }

        return Task.FromResult(
            _results.Count > 0
                ? _results.Dequeue()
                : OperationResult<IReadOnlyList<CanonSearchHit>>.Success([]));
    }
}

internal sealed class FakeCardCatalog(params Card[] cards) : ICardCatalog
{
    private readonly Dictionary<string, Card> _cards = cards
        .ToDictionary(card => card.Id, StringComparer.Ordinal);

    public Task<OperationResult<Card>> GetByIdAsync(
        string cardId,
        CancellationToken cancellationToken = default)
    {
        return _cards.TryGetValue(cardId, out var card)
            ? Task.FromResult(OperationResult<Card>.Success(card))
            : Task.FromResult(OperationResult<Card>.Failure(
                ErrorCodes.CardNotFound,
                $"Card '{cardId}' was not found."));
    }
}

internal sealed class FakeSessionRepository : ISessionRepository
{
    private readonly Dictionary<string, GameState> _sessions = new(StringComparer.Ordinal);

    public bool FailSave { get; set; }

    public int SaveCount { get; private set; }

    public void Seed(string sessionId, GameState state)
    {
        _sessions[sessionId] = state;
    }

    public Task<OperationResult> SaveAsync(
        string sessionId,
        GameState state,
        CancellationToken cancellationToken = default)
    {
        SaveCount++;

        if (FailSave)
        {
            return Task.FromResult(OperationResult.Failure("save_failed", "Save failed."));
        }

        _sessions[sessionId] = state;
        return Task.FromResult(OperationResult.Success());
    }

    public Task<OperationResult<GameState>> GetAsync(
        string sessionId,
        CancellationToken cancellationToken = default)
    {
        return _sessions.TryGetValue(sessionId, out var state)
            ? Task.FromResult(OperationResult<GameState>.Success(state))
            : Task.FromResult(OperationResult<GameState>.Failure(
                ErrorCodes.SessionNotFound,
                $"Session '{sessionId}' was not found."));
    }
}
