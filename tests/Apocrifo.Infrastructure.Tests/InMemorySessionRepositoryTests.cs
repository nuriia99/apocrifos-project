using Apocrifo.Application.Contracts;
using Apocrifo.Domain;
using Apocrifo.Infrastructure.Impl.Sessions;

using FluentAssertions;

using Microsoft.Extensions.Options;

using Xunit;

namespace Apocrifo.Infrastructure.Tests;

public sealed class InMemorySessionRepositoryTests
{
    [Fact]
    public async Task Save_and_get_round_trip()
    {
        var repository = CreateRepository();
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
        var repository = CreateRepository();

        var result = await repository.GetAsync(
            "missing",
            TestContext.Current.CancellationToken);

        result.Error!.Code.Should().Be(ErrorCodes.SessionNotFound);
    }

    [Fact]
    public async Task Expired_session_returns_session_not_found()
    {
        var timeProvider = new ManualTimeProvider(DateTimeOffset.UtcNow);
        var repository = CreateRepository(timeProvider);

        await repository.SaveAsync(
            "session",
            GameState.NewGame("acto1-01"),
            TestContext.Current.CancellationToken);

        timeProvider.Now = timeProvider.Now.AddDays(8);

        var result = await repository.GetAsync(
            "session",
            TestContext.Current.CancellationToken);

        result.Error!.Code.Should().Be(ErrorCodes.SessionNotFound);
    }

    private static InMemorySessionRepository CreateRepository(TimeProvider? timeProvider = null)
    {
        return new InMemorySessionRepository(
            Options.Create(new GameSessionOptions()),
            timeProvider ?? TimeProvider.System);
    }

    private sealed class ManualTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;

        public override DateTimeOffset GetUtcNow()
        {
            return Now;
        }
    }
}
