namespace Apocrifo.Infrastructure.Impl.Cards;

public static class CardCatalogPath
{
    public static string Resolve(string? configuredPath, string contentRootPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(contentRootPath);

        var candidates = new List<string>();

        if (!string.IsNullOrWhiteSpace(configuredPath))
        {
            candidates.Add(Path.GetFullPath(
                Path.IsPathRooted(configuredPath)
                    ? configuredPath
                    : Path.Combine(contentRootPath, configuredPath)));
        }

        candidates.Add(Path.Combine(contentRootPath, "content", "cards"));

        var directory = new DirectoryInfo(contentRootPath);
        while (directory is not null)
        {
            candidates.Add(Path.Combine(directory.FullName, "content", "cards"));
            directory = directory.Parent;
        }

        return candidates.FirstOrDefault(Directory.Exists)
            ?? throw new DirectoryNotFoundException(
                "Cards directory 'content/cards' was not found.");
    }
}
