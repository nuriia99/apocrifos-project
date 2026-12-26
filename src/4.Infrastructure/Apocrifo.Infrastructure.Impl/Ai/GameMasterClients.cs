using Microsoft.Extensions.AI;

namespace Apocrifo.Infrastructure.Impl.Ai;

public sealed record GameMasterClients(IChatClient Primary, IChatClient? Fallback = null);
