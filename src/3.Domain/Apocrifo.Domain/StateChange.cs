using System.Text.Json;

namespace Apocrifo.Domain;

public sealed record StateChange(string Op, string Path, JsonElement Value)
{
    public const string Set = "set";
    public const string Inc = "inc";
    public const string Add = "add";
    public const string Remove = "remove";
    public const string Move = "move";
}
