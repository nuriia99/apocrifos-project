using Apocrifo.Application.Contracts;
using Apocrifo.Domain;
using Apocrifo.Domain.RepositoryContracts;
using Apocrifo.XCutting;

using Microsoft.Extensions.Logging;

namespace Apocrifo.Application.Impl;

public sealed class PlayFreeActionHandler(
    ICardCatalog cardCatalog,
    ISessionRepository sessions,
    IActionLogRepository actionLogs,
    ISessionTokenService tokens,
    IGameMaster gameMaster,
    ICanonSearcher canonSearcher,
    TimeProvider timeProvider,
    ILogger<PlayFreeActionHandler> logger)
{
    private const int CanonExcerptCount = 5;

    public async Task<OperationResult<FreeActionResult>> HandleAsync(
        string sessionToken,
        string playerAction,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(playerAction);

        var sessionId = tokens.HashToken(sessionToken);
        var stateResult = await sessions.GetAsync(sessionId, cancellationToken);
        if (stateResult.IsFailure)
        {
            return stateResult.ToFailure<FreeActionResult>();
        }

        var state = stateResult.Value!;
        var cardResult = await cardCatalog.GetByIdAsync(state.SceneId, cancellationToken);
        if (cardResult.IsFailure)
        {
            return cardResult.ToFailure<FreeActionResult>();
        }

        var card = cardResult.Value!;
        var draft = new ActionLogDraft(sessionId, state.Turn, card.Id, playerAction);
        var result = await ExecuteAsync(state, card, draft, cancellationToken);
        await PersistLogAsync(draft, cancellationToken);
        return result;
    }

    private async Task<OperationResult<FreeActionResult>> ExecuteAsync(
        GameState state,
        Card card,
        ActionLogDraft draft,
        CancellationToken cancellationToken)
    {
        var excerpts = await FindExcerptsAsync(draft.PlayerAction, cancellationToken);
        var allowedCitations = excerpts
            .Select(excerpt => excerpt.Citation)
            .ToHashSet(StringComparer.Ordinal);
        var request = new MasterRequest(
            state,
            card,
            draft.PlayerAction,
            CanonExcerpts: excerpts);

        var first = await gameMaster.RespondAsync(request, cancellationToken);
        draft.Add(first);
        if (first.Response.IsFailure)
        {
            return Fail(draft, first.Response.Error!);
        }

        var response = WithValidCitations(first.Response.Value!, allowedCitations);
        if (!response.Accepted)
        {
            draft.SetVerdict(ActionLogVerdict.Rejected, response.RejectionReason);
            return Success(response, state, card);
        }

        var applied = Apply(state, response);
        if (applied.IsFailure)
        {
            draft.RetryReason = applied.Error!.Message;
            var retryRequest = request with { Feedback = applied.Error.Message };
            var retry = await gameMaster.RespondAsync(retryRequest, cancellationToken);
            draft.Add(retry);
            if (retry.Response.IsFailure)
            {
                return Fail(draft, retry.Response.Error!);
            }

            response = WithValidCitations(retry.Response.Value!, allowedCitations);
            if (!response.Accepted)
            {
                draft.SetVerdict(ActionLogVerdict.Rejected, response.RejectionReason);
                return Success(response, state, card);
            }

            applied = Apply(state, response);
            if (applied.IsFailure)
            {
                var degraded = Degraded();
                draft.SetVerdict(ActionLogVerdict.Degraded, degraded.RejectionReason);
                draft.ErrorCode = applied.Error!.Code;
                return Success(degraded, state, card);
            }
        }

        var nextState = applied.Value!;
        var save = await sessions.SaveAsync(draft.SessionId, nextState, cancellationToken);
        if (save.IsFailure)
        {
            return Fail(draft, save.Error!);
        }

        var nextCard = await cardCatalog.GetByIdAsync(nextState.SceneId, cancellationToken);
        if (nextCard.IsFailure)
        {
            return Fail(draft, nextCard.Error!);
        }

        draft.SetVerdict(ActionLogVerdict.Applied, null);
        return Success(response, nextState, nextCard.Value!);
    }

    private async Task<IReadOnlyList<CanonExcerpt>> FindExcerptsAsync(
        string query,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await canonSearcher.SearchAsync(
                query,
                CanonExcerptCount,
                cancellationToken);
            if (result.IsSuccess)
            {
                return result.Value!
                    .Select(hit => new CanonExcerpt(
                        hit.Chunk.Citation,
                        hit.Chunk.Heading,
                        hit.Chunk.Content))
                    .ToList();
            }

            logger.LogWarning(
                "Canon search returned {Code}; continuing without canon excerpts.",
                result.Error!.Code);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogWarning(
                exception,
                "Canon search failed; continuing without canon excerpts.");
        }

        return [];
    }

    private static MasterResponse WithValidCitations(
        MasterResponse response,
        IReadOnlySet<string> allowedCitations)
    {
        IReadOnlyList<string> citations = response.Citations is null
            ? []
            : response.Citations
                .Where(allowedCitations.Contains)
                .Distinct(StringComparer.Ordinal)
                .ToArray();

        return response with { Citations = citations };
    }

    private async Task PersistLogAsync(
        ActionLogDraft draft,
        CancellationToken cancellationToken)
    {
        var entry = draft.ToEntry(timeProvider.GetUtcNow());

        try
        {
            var save = await actionLogs.AddAsync(entry, cancellationToken);
            if (save.IsFailure)
            {
                logger.LogWarning(
                    "Action log could not be persisted for session {SessionId}: {Code}.",
                    entry.SessionId,
                    save.Error!.Code);
            }
        }
        catch (Exception exception)
        {
            logger.LogError(
                exception,
                "Action log could not be persisted for session {SessionId}.",
                entry.SessionId);
        }
    }

    private static OperationResult<FreeActionResult> Fail(
        ActionLogDraft draft,
        OperationError error)
    {
        draft.SetVerdict(ActionLogVerdict.Failed, error.Message);
        draft.ErrorCode = error.Code;
        return OperationResult<FreeActionResult>.Failure(error);
    }

    private static OperationResult<GameState> Apply(GameState state, MasterResponse response)
    {
        if (response.StateChanges is null)
        {
            return OperationResult<GameState>.Failure(
                ErrorCodes.MasterInvalidResponse,
                "El Máster no devolvió cambios.");
        }

        return GameEngine.ApplyMasterChanges(state, response.StateChanges);
    }

    private static OperationResult<FreeActionResult> Success(
        MasterResponse master,
        GameState state,
        Card card)
    {
        return OperationResult<FreeActionResult>.Success(
            new FreeActionResult(master, new SessionView(state, card)));
    }

    private static MasterResponse Degraded()
    {
        return new MasterResponse(
            "El mundo no cede a esa acción. Lo escrito resiste; busca otra forma.",
            false,
            "No es posible según el Canon.",
            [],
            []);
    }

    private sealed class ActionLogDraft(
        string sessionId,
        int turn,
        string cardId,
        string playerAction)
    {
        public string SessionId { get; } = sessionId;

        public string PlayerAction { get; } = playerAction;

        public int AttemptCount { get; private set; }

        public string Model { get; private set; } = string.Empty;

        public string Proposal { get; private set; } = string.Empty;

        public string? RetryReason { get; set; }

        public ActionLogVerdict Verdict { get; private set; } = ActionLogVerdict.Failed;

        public string? VerdictReason { get; private set; }

        public string? ErrorCode { get; set; }

        public TimeSpan Latency { get; private set; }

        public long InputTokens { get; private set; }

        public long OutputTokens { get; private set; }

        public decimal CostUsd { get; private set; }

        public void Add(MasterCall call)
        {
            AttemptCount++;
            Latency += call.Latency;
            InputTokens += call.InputTokens;
            OutputTokens += call.OutputTokens;
            CostUsd += call.CostUsd;

            if (!string.IsNullOrWhiteSpace(call.Model))
            {
                Model = call.Model;
            }

            if (!string.IsNullOrWhiteSpace(call.RawResponse))
            {
                Proposal = call.RawResponse;
            }
        }

        public void SetVerdict(ActionLogVerdict verdict, string? reason)
        {
            Verdict = verdict;
            VerdictReason = reason;
        }

        public ActionLogEntry ToEntry(DateTimeOffset createdAt)
        {
            return new ActionLogEntry(
                SessionId,
                turn,
                cardId,
                PlayerAction,
                Model,
                Proposal,
                Verdict,
                VerdictReason,
                ErrorCode,
                AttemptCount,
                RetryReason,
                Latency,
                InputTokens,
                OutputTokens,
                CostUsd,
                createdAt);
        }
    }
}
