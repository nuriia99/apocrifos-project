using Apocrifo.Presentation.Contracts;

namespace Apocrifo.Presentation.WebApp.Services;

public sealed class GameSessionState(GameApiClient api)
{
    private readonly List<string> _log = [];

    public SessionResponse? Session { get; private set; }

    public IReadOnlyList<string> Log => _log;

    public bool IsBusy { get; private set; }

    public string? Error { get; private set; }

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        Error = null;

        try
        {
            var result = await api.StartAsync(cancellationToken);
            if (result.IsFailure)
            {
                Error = result.Error!.Message;
                return;
            }

            Session = result.Value!;
            _log.Clear();
            _log.Add($"Empiezas en: {Session.Card.Title}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    public async Task FreeActionAsync(
        string action,
        CancellationToken cancellationToken = default)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        Error = null;

        try
        {
            var result = await api.FreeActionAsync(action, cancellationToken);
            if (result.IsFailure)
            {
                Error = result.Error!.Message;
                return;
            }

            var free = result.Value!;
            Session = free.Session;
            _log.Add($"Dices: {action}");
            _log.Add($"— {free.Narration}");
            if (!free.Accepted)
            {
                Error = free.RejectionReason;
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    public async Task PlayAsync(
        ChoiceResponse choice,
        CancellationToken cancellationToken = default)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        Error = null;

        try
        {
            var result = await api.PlayAsync(choice.Id, cancellationToken);
            if (result.IsFailure)
            {
                Error = result.Error!.Message;
                return;
            }

            Session = result.Value!;
            _log.Add($"Eliges: {choice.Text}");
            _log.Add($"— {Session.Card.Title}");
        }
        finally
        {
            IsBusy = false;
        }
    }
}
