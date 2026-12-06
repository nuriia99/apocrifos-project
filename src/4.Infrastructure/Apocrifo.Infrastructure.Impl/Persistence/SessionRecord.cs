namespace Apocrifo.Infrastructure.Impl.Persistence;

public sealed class SessionRecord
{
    public string Id { get; set; } = string.Empty;

    public string StateJson { get; set; } = "{}";

    public DateTimeOffset UpdatedAt { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }
}
