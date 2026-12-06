using System.ComponentModel.DataAnnotations;

namespace Apocrifo.Presentation.Contracts;

public sealed record PlayChoiceRequest([param: Required] string ChoiceId);
