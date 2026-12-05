using Apocrifo.Domain;
using Apocrifo.Infrastructure.Impl.Sessions;

using FluentAssertions;

using Xunit;

namespace Apocrifo.Infrastructure.Tests;

public sealed class InMemorySessionRepositoryTests
{
    [Fact]
    public async Task Save_and_get_round_trip()
    {
        var repository = new InMemorySessionRepository();
        var state = GameState.NewGame("acto1-01");

        var save = await repository.SaveAsync(
            "session",
            state,
            TestContext.Current.CancellationToken);

        var get = await repository.GetAsync(
            "session",
            TestContext.Current.CancellationToken);

        save.IsSuccess.Should().BeTrue();
        get.IsSuccess.Should().BeTrue();
        get.Value!.SceneId.Should().Be("acto1-01");
    }

    [Fact]
    public async Task Missing_session_returns_session_not_found()
    {
        var repository = new InMemorySessionRepository();

        var result = await repository.GetAsync(
            "missing",
            TestContext.Current.CancellationToken);

        result.Error!.Code.Should().Be(ErrorCodes.SessionNotFound);
    }
}
