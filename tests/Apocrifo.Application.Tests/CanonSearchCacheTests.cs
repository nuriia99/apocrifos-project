using Apocrifo.Application.Contracts;
using Apocrifo.Application.Impl;
using Apocrifo.Application.Impl.Options;
using Apocrifo.XCutting;

using FluentAssertions;

using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using Xunit;

namespace Apocrifo.Application.Tests;

public sealed class CanonSearchCacheTests
{
    [Fact]
    public async Task GetOrAddAsync_logs_miss_then_hit_without_logging_the_query()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions
        {
            SizeLimit = new CanonSearchCacheOptions().SizeLimit
        });
        var logger = new RecordingLogger<CanonSearchCache>();
        var searchCache = new CanonSearchCache(
            cache,
            Options.Create(new CanonSearchCacheOptions()),
            logger);
        var factoryCalls = 0;
        var expected = OperationResult<IReadOnlyList<CanonSearchHit>>.Success(
            [new CanonSearchHit(
                CanonSearchTestData.Chunk("a"),
                0.9,
                0.8,
                0.7)]);
        Task<OperationResult<IReadOnlyList<CanonSearchHit>>> Factory(CancellationToken _)
        {
            factoryCalls++;
            return Task.FromResult(expected);
        }

        var first = await searchCache.GetOrAddAsync(
            "los tachones",
            maxResults: 5,
            Factory,
            TestContext.Current.CancellationToken);
        var second = await searchCache.GetOrAddAsync(
            "los tachones",
            maxResults: 5,
            Factory,
            TestContext.Current.CancellationToken);

        first.IsSuccess.Should().BeTrue();
        second.IsSuccess.Should().BeTrue();
        factoryCalls.Should().Be(1);
        logger.Messages.Should().Contain(message => message.Contains("cache miss"));
        logger.Messages.Should().Contain(message => message.Contains("cache stored 1 hits"));
        logger.Messages.Should().Contain(message => message.Contains("cache hit"));
        logger.Messages.Should().NotContain(message => message.Contains("los tachones"));
    }

    [Fact]
    public void Validators_accept_default_options()
    {
        new CanonSearchOptionsValidator()
            .Validate(null, new CanonSearchOptions())
            .Succeeded.Should().BeTrue();
        new CanonSearchCacheOptionsValidator()
            .Validate(null, new CanonSearchCacheOptions())
            .Succeeded.Should().BeTrue();
    }

    [Theory]
    [InlineData(0, 20, "*DefaultMaxResults*")]
    [InlineData(-1, 20, "*DefaultMaxResults*")]
    [InlineData(5, 0, "*CandidateCount*")]
    [InlineData(5, -2, "*CandidateCount*")]
    public void CanonSearchOptionsValidator_rejects_invalid_values(
        int defaultMaxResults,
        int candidateCount,
        string expectedMessage)
    {
        var result = new CanonSearchOptionsValidator().Validate(
            null,
            new CanonSearchOptions
            {
                DefaultMaxResults = defaultMaxResults,
                CandidateCount = candidateCount
            });

        result.Failed.Should().BeTrue();
        result.Failures.Should().Contain(message => message.Contains(
            expectedMessage.Trim('*'),
            StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(0, 300)]
    [InlineData(-1, 300)]
    [InlineData(256, 0)]
    [InlineData(256, -5)]
    public void CanonSearchCacheOptionsValidator_rejects_invalid_values(
        int sizeLimit,
        int durationSeconds)
    {
        var result = new CanonSearchCacheOptionsValidator().Validate(
            null,
            new CanonSearchCacheOptions
            {
                SizeLimit = sizeLimit,
                Duration = TimeSpan.FromSeconds(durationSeconds)
            });

        result.Failed.Should().BeTrue();
        result.Failures.Should().NotBeEmpty();
    }

    private sealed class RecordingLogger<T> : ILogger<T>
    {
        public List<string> Messages { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
        {
            return null;
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Messages.Add(formatter(state, exception));
        }
    }
}
