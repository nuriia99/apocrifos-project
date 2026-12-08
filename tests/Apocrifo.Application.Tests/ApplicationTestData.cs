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
    private readonly Queue<OperationResult<MasterResponse>> _responses = new();

    public List<MasterRequest> Requests { get; } = [];

    public void Enqueue(OperationResult<MasterResponse> response)
    {
        _responses.Enqueue(response);
    }

    public Task<OperationResult<MasterResponse>> RespondAsync(
        MasterRequest request,
        CancellationToken cancellationToken = default)
    {
        Requests.Add(request);
        return Task.FromResult(_responses.Dequeue());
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
