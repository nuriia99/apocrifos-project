namespace Apocrifo.Presentation.Contracts;

public sealed record CardResponse(
    string Id,
    int Act,
    string Type,
    string Title,
    string Body,
    IReadOnlyList<ChoiceResponse> Choices);
