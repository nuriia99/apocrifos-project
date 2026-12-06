using Apocrifo.Domain;

namespace Apocrifo.Application.Contracts;

public sealed record SessionView(GameState State, Card Card);
