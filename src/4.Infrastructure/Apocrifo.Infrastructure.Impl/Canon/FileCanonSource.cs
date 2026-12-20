using Apocrifo.Application.Contracts;
using Apocrifo.Domain;
using Apocrifo.XCutting;

namespace Apocrifo.Infrastructure.Impl.Canon;

public sealed class FileCanonSource : ICanonSource
{
    private readonly string _canonDirectory;

    public FileCanonSource(string canonDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(canonDirectory);
        _canonDirectory = canonDirectory;
    }

    public async Task<OperationResult<IReadOnlyList<CanonDocument>>> LoadAsync(
        CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(_canonDirectory))
        {
            return OperationResult<IReadOnlyList<CanonDocument>>.Failure(
                ErrorCodes.CanonUnavailable,
                $"Canon directory '{_canonDirectory}' was not found.");
        }

        string[] files;
        try
        {
            files = Directory
                .EnumerateFiles(_canonDirectory, "*.md", SearchOption.TopDirectoryOnly)
                .OrderBy(file => file, StringComparer.Ordinal)
                .ToArray();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return OperationResult<IReadOnlyList<CanonDocument>>.Failure(
                ErrorCodes.CanonUnavailable,
                $"Canon directory '{_canonDirectory}' could not be read: {exception.Message}");
        }

        if (files.Length == 0)
        {
            return OperationResult<IReadOnlyList<CanonDocument>>.Failure(
                ErrorCodes.CanonEmpty,
                $"Canon directory '{_canonDirectory}' has no markdown files.");
        }

        var documents = new List<CanonDocument>(files.Length);
        foreach (var file in files)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var markdown = await File.ReadAllTextAsync(file, cancellationToken);
                documents.Add(new CanonDocument(Path.GetFileNameWithoutExtension(file), markdown));
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                return OperationResult<IReadOnlyList<CanonDocument>>.Failure(
                    ErrorCodes.CanonUnavailable,
                    $"Canon file '{file}' could not be read: {exception.Message}");
            }
        }

        return OperationResult<IReadOnlyList<CanonDocument>>.Success(documents);
    }
}
