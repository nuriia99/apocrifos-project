using Apocrifo.Domain;
using Apocrifo.Infrastructure.Impl.Persistence;

using FluentAssertions;

using Microsoft.EntityFrameworkCore;

using Xunit;

namespace Apocrifo.Infrastructure.Tests;

public sealed class EfActionLogRepositoryTests
{
    [Fact]
    public async Task AddAsync_persists_the_entry()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var dbContext = new AppDbContext(options);
        var repository = new EfActionLogRepository(dbContext);
        var createdAt = new DateTimeOffset(2026, 12, 12, 19, 0, 0, TimeSpan.Zero);
        var entry = new ActionLogEntry(
            "session",
            Turn: 3,
            CardId: "acto1-03",
            PlayerAction: "rompo el sello",
            Model: "gemini-3.5-flash-lite",
            Proposal: """{"narration":"ok"}""",
            Verdict: ActionLogVerdict.Degraded,
            VerdictReason: "No es posible según el Canon.",
            ErrorCode: ErrorCodes.InvariantViolated,
            AttemptCount: 2,
            RetryReason: "stats.fatiga would be negative.",
            Latency: TimeSpan.FromMilliseconds(12.4),
            InputTokens: 100,
            OutputTokens: 50,
            CostUsd: 0.001m,
            CreatedAt: createdAt);

        var result = await repository.AddAsync(
            entry,
            TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        var record = await dbContext.ActionLogs.SingleAsync(
            TestContext.Current.CancellationToken);
        record.SessionId.Should().Be("session");
        record.Turn.Should().Be(3);
        record.CardId.Should().Be("acto1-03");
        record.PlayerAction.Should().Be("rompo el sello");
        record.Model.Should().Be("gemini-3.5-flash-lite");
        record.Proposal.Should().Be("""{"narration":"ok"}""");
        record.Verdict.Should().Be("Degraded");
        record.VerdictReason.Should().Be("No es posible según el Canon.");
        record.ErrorCode.Should().Be(ErrorCodes.InvariantViolated);
        record.AttemptCount.Should().Be(2);
        record.RetryReason.Should().Be("stats.fatiga would be negative.");
        record.LatencyMs.Should().Be(13);
        record.InputTokens.Should().Be(100);
        record.OutputTokens.Should().Be(50);
        record.CostUsd.Should().Be(0.001m);
        record.CreatedAt.Should().Be(createdAt);
    }
}
