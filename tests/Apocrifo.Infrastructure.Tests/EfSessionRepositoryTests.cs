using Apocrifo.Application.Contracts;
using Apocrifo.Domain;
using Apocrifo.Infrastructure.Impl.Persistence;

using FluentAssertions;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

using Xunit;

namespace Apocrifo.Infrastructure.Tests;

public sealed class EfSessionRepositoryTests
{
    [Fact]
    public async Task Save_and_get_round_trip()
    {
        await using var context = CreateContext();
        var repository = CreateRepository(context);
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
    public async Task Save_updates_an_existing_session()
    {
        await using var context = CreateContext();
        var repository = CreateRepository(context);

        await repository.SaveAsync(
            "session",
            GameState.NewGame("acto1-01"),
            TestContext.Current.CancellationToken);

        var next = new GameState(
            "acto1-02",
            new Dictionary<string, int> { ["fatiga"] = 1 },
            new HashSet<string> { "sello_roto" },
            new HashSet<string>(),
            2);

        await repository.SaveAsync(
            "session",
            next,
            TestContext.Current.CancellationToken);

        var get = await repository.GetAsync(
            "session",
            TestContext.Current.CancellationToken);

        get.Value!.SceneId.Should().Be("acto1-02");
        get.Value.Stats["fatiga"].Should().Be(1);
        get.Value.Flags.Should().Contain("sello_roto");
    }

    [Fact]
    public async Task Missing_session_returns_session_not_found()
    {
        await using var context = CreateContext();
        var repository = CreateRepository(context);

        var result = await repository.GetAsync(
            "missing",
            TestContext.Current.CancellationToken);

        result.Error!.Code.Should().Be(ErrorCodes.SessionNotFound);
    }

    [Fact]
    public async Task Expired_session_returns_session_not_found()
    {
        await using var context = CreateContext();
        context.Sessions.Add(new SessionRecord
        {
            Id = "expired",
            StateJson = GameStateSerializer.Serialize(GameState.NewGame("acto1-01")),
            UpdatedAt = DateTimeOffset.UtcNow.AddDays(-8),
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(-1)
        });
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var repository = CreateRepository(context);

        var result = await repository.GetAsync(
            "expired",
            TestContext.Current.CancellationToken);

        result.Error!.Code.Should().Be(ErrorCodes.SessionNotFound);
    }

    [Fact]
    public async Task Corrupt_state_returns_invalid_state()
    {
        await using var context = CreateContext();
        context.Sessions.Add(new SessionRecord
        {
            Id = "broken",
            StateJson = "not json",
            UpdatedAt = DateTimeOffset.UtcNow,
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(1)
        });
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var repository = CreateRepository(context);

        var result = await repository.GetAsync(
            "broken",
            TestContext.Current.CancellationToken);

        result.Error!.Code.Should().Be(ErrorCodes.InvalidState);
    }

    private static EfSessionRepository CreateRepository(AppDbContext context)
    {
        return new EfSessionRepository(
            context,
            Options.Create(new GameSessionOptions()),
            TimeProvider.System);
    }

    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        return new AppDbContext(options);
    }
}
