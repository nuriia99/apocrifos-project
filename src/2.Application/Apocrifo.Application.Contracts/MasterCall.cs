using Apocrifo.XCutting;

namespace Apocrifo.Application.Contracts;

public sealed record MasterCall(
    OperationResult<MasterResponse> Response,
    string Model,
    string RawResponse,
    long InputTokens,
    long OutputTokens,
    TimeSpan Latency,
    decimal CostUsd);
