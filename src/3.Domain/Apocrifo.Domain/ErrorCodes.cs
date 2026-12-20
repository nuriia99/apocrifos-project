namespace Apocrifo.Domain;

public static class ErrorCodes
{
    public const string CardNotFound = "card_not_found";
    public const string CardInvalid = "card_invalid";
    public const string ChoiceNotFound = "choice_not_found";
    public const string ChoiceLocked = "choice_locked";
    public const string InvalidRequirement = "invalid_requirement";
    public const string InvalidPath = "invalid_path";
    public const string InvalidOperation = "invalid_operation";
    public const string InvalidValue = "invalid_value";
    public const string InvariantViolated = "invariant_violated";
    public const string UnsupportedOperation = "unsupported_operation";
    public const string TooManyChanges = "too_many_changes";
    public const string SessionNotFound = "session_not_found";
    public const string InvalidState = "invalid_state";
    public const string MasterUnavailable = "master_unavailable";
    public const string MasterQuotaExhausted = "master_quota_exhausted";
    public const string MasterEmptyResponse = "master_empty_response";
    public const string MasterInvalidJson = "master_invalid_json";
    public const string MasterInvalidResponse = "master_invalid_response";
    public const string CanonUnavailable = "canon_unavailable";
    public const string CanonEmpty = "canon_empty";
    public const string CanonIndexFailed = "canon_index_failed";
    public const string CanonSearchFailed = "canon_search_failed";
    public const string InvalidEmbedding = "invalid_embedding";
}
