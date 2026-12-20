namespace Apocrifo.Tools.Evals;

internal sealed record EvalCommandLine(
    string? CasesPath,
    string? CardsPath,
    string? CacheDirectory,
    string? BaselinePath,
    string? Model,
    bool Refresh,
    bool WriteBaseline,
    TimeSpan LiveDelay)
{
    public static EvalCommandLine Parse(string[] args)
    {
        string? casesPath = null;
        string? cardsPath = null;
        string? cacheDirectory = null;
        string? baselinePath = null;
        string? model = null;
        var refresh = false;
        var writeBaseline = false;
        var liveDelay = TimeSpan.Zero;

        for (var index = 0; index < args.Length; index++)
        {
            switch (args[index])
            {
                case "--cases":
                    casesPath = Path.GetFullPath(NextValue(args, ref index));
                    break;
                case "--cards":
                    cardsPath = Path.GetFullPath(NextValue(args, ref index));
                    break;
                case "--cache":
                    cacheDirectory = Path.GetFullPath(NextValue(args, ref index));
                    break;
                case "--baseline":
                    baselinePath = Path.GetFullPath(NextValue(args, ref index));
                    break;
                case "--model":
                    model = NextValue(args, ref index);
                    break;
                case "--refresh":
                    refresh = true;
                    break;
                case "--write-baseline":
                    writeBaseline = true;
                    break;
                case "--delay-ms":
                    var rawDelay = NextValue(args, ref index);
                    if (!int.TryParse(rawDelay, out var delayMs) || delayMs < 0)
                    {
                        throw new ArgumentException("--delay-ms needs a non-negative integer.");
                    }

                    liveDelay = TimeSpan.FromMilliseconds(delayMs);
                    break;
                default:
                    throw new ArgumentException($"Unknown option '{args[index]}'.");
            }
        }

        return new EvalCommandLine(
            casesPath,
            cardsPath,
            cacheDirectory,
            baselinePath,
            model,
            refresh,
            writeBaseline,
            liveDelay);
    }

    private static string NextValue(string[] args, ref int index)
    {
        if (index + 1 >= args.Length)
        {
            throw new ArgumentException($"Missing value for '{args[index]}'.");
        }

        index++;
        return args[index];
    }
}
