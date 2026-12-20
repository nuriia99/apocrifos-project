namespace Apocrifo.Tools.Evals;

internal static class EvalPaths
{
    public static string FindContentDirectory()
    {
        foreach (var start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
        {
            var directory = new DirectoryInfo(start);
            while (directory is not null)
            {
                var candidate = Path.Combine(directory.FullName, "content", "evals", "cases.jsonl");
                if (File.Exists(candidate))
                {
                    return Path.Combine(directory.FullName, "content");
                }

                directory = directory.Parent;
            }
        }

        throw new DirectoryNotFoundException(
            "No se encontró 'content/evals/cases.jsonl'. Ejecuta desde la raíz del repo o pasa --cases.");
    }
}
