namespace Apocrifo.Presentation.Contracts;

public sealed record ChoiceResponse(string Id, string Text, string? Requires, string? Context = null);
