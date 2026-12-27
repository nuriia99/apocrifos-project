using Apocrifo.Application.Contracts;

using Microsoft.Extensions.Options;

namespace Apocrifo.Application.Impl.Options;

public sealed class CanonSearchCacheOptionsValidator : IValidateOptions<CanonSearchCacheOptions>
{
    public ValidateOptionsResult Validate(string? name, CanonSearchCacheOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var failures = new List<string>();
        if (options.SizeLimit < 1)
        {
            failures.Add("CanonSearchCache:SizeLimit must be greater than zero.");
        }

        if (options.Duration <= TimeSpan.Zero)
        {
            failures.Add("CanonSearchCache:Duration must be greater than zero.");
        }

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }
}
