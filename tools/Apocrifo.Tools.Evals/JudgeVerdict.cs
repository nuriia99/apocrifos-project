namespace Apocrifo.Tools.Evals;

internal sealed record JudgeVerdict(
    bool CanonPass,
    int ToneLevel,
    string Reason);
