namespace Apocrifo.Presentation.WebApp.Services;

public sealed class ChoiceDeckState
{
    private readonly HashSet<string> _flipped = new(StringComparer.Ordinal);

    public bool IsFlipped(string choiceId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(choiceId);
        return _flipped.Contains(choiceId);
    }

    public void Toggle(string choiceId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(choiceId);
        if (!_flipped.Remove(choiceId))
        {
            _flipped.Add(choiceId);
        }
    }

    public void Reset()
    {
        _flipped.Clear();
    }
}
