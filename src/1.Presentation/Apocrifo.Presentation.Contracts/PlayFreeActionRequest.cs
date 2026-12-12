using System.ComponentModel.DataAnnotations;

namespace Apocrifo.Presentation.Contracts;

public sealed record PlayFreeActionRequest([param: Required] string Action);
