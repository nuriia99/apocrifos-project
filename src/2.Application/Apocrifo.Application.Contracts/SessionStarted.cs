namespace Apocrifo.Application.Contracts;

public sealed record SessionStarted(string SessionToken, SessionView Session);
