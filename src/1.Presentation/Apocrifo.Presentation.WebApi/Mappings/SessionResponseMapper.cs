using Apocrifo.Application.Contracts;
using Apocrifo.Domain;
using Apocrifo.Presentation.Contracts;

namespace Apocrifo.Presentation.WebApi.Mappings;

public static class SessionResponseMapper
{
    public static SessionResponse ToResponse(SessionView session)
    {
        ArgumentNullException.ThrowIfNull(session);

        return new SessionResponse(
            ToResponse(session.State),
            ToResponse(session.Card));
    }

    public static FreeActionResponse ToResponse(FreeActionResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        return new FreeActionResponse(
            result.Master.Narration,
            result.Master.Accepted,
            result.Master.RejectionReason,
            ToResponse(result.Session),
            result.Master.Citations ?? []);
    }

    private static GameStateResponse ToResponse(GameState state)
    {
        return new GameStateResponse(
            state.SceneId,
            state.Stats,
            state.Flags.OrderBy(flag => flag, StringComparer.Ordinal).ToArray(),
            state.Inventory.OrderBy(item => item, StringComparer.Ordinal).ToArray(),
            state.Turn);
    }

    private static CardResponse ToResponse(Card card)
    {
        return new CardResponse(
            card.Id,
            card.Act,
            card.Type.ToString().ToLowerInvariant(),
            card.Title,
            card.Body,
            card.Choices
                .Select(choice => new ChoiceResponse(choice.Id, choice.Text, choice.Requires, choice.Context))
                .ToArray());
    }
}
