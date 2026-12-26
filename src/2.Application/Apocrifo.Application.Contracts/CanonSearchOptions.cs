namespace Apocrifo.Application.Contracts;

public sealed class CanonSearchOptions
{
    public const string SectionName = "CanonSearch";

    public int DefaultMaxResults { get; set; } = 5;

    public int CandidateCount { get; set; } = 20;
}
