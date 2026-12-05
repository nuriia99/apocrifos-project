using System.Text.RegularExpressions;

using Apocrifo.XCutting;

namespace Apocrifo.Domain;

public static partial class CardValidator
{
    private const int MaxBodyLength = 400;
    private const int MinChoices = 2;
    private const int MaxChoices = 4;

    public static OperationResult Validate(Card card)
    {
        ArgumentNullException.ThrowIfNull(card);

        if (!IsKebabCase(card.Id))
        {
            return Invalid(card, "id must be ASCII kebab-case.");
        }

        if (card.Act is < 1 or > 3)
        {
            return Invalid(card, "act must be between 1 and 3.");
        }

        if (string.IsNullOrWhiteSpace(card.Title))
        {
            return Invalid(card, "title is required.");
        }

        if (string.IsNullOrWhiteSpace(card.Body) || card.Body.Length > MaxBodyLength)
        {
            return Invalid(card, $"body must have between 1 and {MaxBodyLength} characters.");
        }

        var choices = card.Choices;
        if (choices is null || choices.Count is < MinChoices or > MaxChoices)
        {
            return Invalid(card, $"a card needs between {MinChoices} and {MaxChoices} choices.");
        }

        if (!choices.Any(choice => string.IsNullOrWhiteSpace(choice.Requires)))
        {
            return Invalid(card, "at least one choice must be available without requirements.");
        }

        if (choices.Select(choice => choice.Id).Distinct(StringComparer.Ordinal).Count() != choices.Count)
        {
            return Invalid(card, "choice ids must be unique.");
        }

        foreach (var choice in choices)
        {
            if (!IsKebabCase(choice.Id))
            {
                return Invalid(card, $"choice id '{choice.Id}' must be ASCII kebab-case.");
            }

            if (string.IsNullOrWhiteSpace(choice.Text))
            {
                return Invalid(card, $"choice '{choice.Id}' needs text.");
            }
        }

        return OperationResult.Success();
    }

    private static OperationResult Invalid(Card card, string reason)
    {
        return OperationResult.Failure(ErrorCodes.CardInvalid, $"Card '{card.Id}' is invalid: {reason}");
    }

    private static bool IsKebabCase(string value)
    {
        return !string.IsNullOrWhiteSpace(value) && KebabCaseRegex().IsMatch(value);
    }

    [GeneratedRegex("^[a-z0-9]+(?:-[a-z0-9]+)*$")]
    private static partial Regex KebabCaseRegex();
}
