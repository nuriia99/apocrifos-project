using Apocrifo.Domain;
using Apocrifo.Presentation.Contracts;
using Apocrifo.XCutting;

namespace Apocrifo.Presentation.WebApp.Services;

public sealed class GameSessionState(GameApiClient api)
{
    private const string SessionTokenMissing = "session_token_missing";

    private readonly List<string> _log = [];

    public SessionResponse? Session { get; private set; }

    public IReadOnlyList<string> Log => _log;

    public bool IsBusy { get; private set; }

    public string? Error { get; private set; }

    public async Task ResumeAsync(CancellationToken cancellationToken = default)
    {
        await RunAsync(
            token => api.GetCurrentAsync(token),
            session =>
            {
                Session = session;
                _log.Clear();
                _log.Add($"Estás en: {session.Card.Title}");
            },
            cancellationToken,
            ignoreMissingSession: true);
    }

    public async Task PlayAsync(
        ChoiceResponse choice,
        CancellationToken cancellationToken = default)
    {
        await RunAsync(
            token => api.PlayAsync(choice.Id, token),
            session =>
            {
                Session = session;
                _log.Add($"Eliges: {choice.Text}");
                _log.Add($"— {session.Card.Title}");
            },
            cancellationToken);
    }

    public async Task FreeActionAsync(
        string action,
        CancellationToken cancellationToken = default)
    {
        await RunAsync(
            token => api.FreeActionAsync(action, token),
            free =>
            {
                Session = free.Session;
                _log.Add($"Dices: {action}");
                _log.Add($"— {free.Narration}");
                if (free.Citations is { Count: > 0 })
                {
                    _log.Add($"Fuentes: {string.Join(", ", free.Citations)}");
                }

                if (!free.Accepted)
                {
                    Error = free.RejectionReason;
                }
            },
            cancellationToken);
    }

    private async Task RunAsync<T>(
        Func<CancellationToken, Task<OperationResult<T>>> operation,
        Action<T> apply,
        CancellationToken cancellationToken,
        bool ignoreMissingSession = false)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        Error = null;

        try
        {
            var result = await operation(cancellationToken);
            if (result.IsFailure)
            {
                if (ignoreMissingSession && IsMissingSession(result.Error!.Code))
                {
                    return;
                }

                Error = result.Error!.Message;
                return;
            }

            apply(result.Value!);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private static bool IsMissingSession(string code)
    {
        return code is ErrorCodes.SessionNotFound or SessionTokenMissing;
    }
}
