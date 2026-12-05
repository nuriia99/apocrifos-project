using Apocrifo.Domain;

namespace Apocrifo.Application.Contracts;

public sealed record SessionStarted(string SessionId, GameState State);
