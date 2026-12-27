using Apocrifo.Application.Contracts;

using Microsoft.Extensions.Options;

namespace Apocrifo.Application.Impl.Options;

public sealed class CanonSearchOptionsValidator : IValidateOptions<CanonSearchOptions>
{
    public ValidateOptionsResult Validate(string? name, CanonSearchOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var failures = new List<string>();
        if (options.DefaultMaxResults < 1)
        {
            failures.Add("CanonSearch:DefaultMaxResults must be greater than zero.");
        }

        if (options.CandidateCount < 1)
        {
            failures.Add("CanonSearch:CandidateCount must be greater than zero.");
        }

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }
}
