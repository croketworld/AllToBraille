using System.Text.Json;

namespace AllToBraille.Core.Documents;

/// <summary>Turns files, folders and lists into the documents to convert.</summary>
public static class InputList
{
    private static readonly StringComparer PathComparer = OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    /// <summary>Finds the documents of the inputs, without repeating any.</summary>
    /// <param name="inputs">Files, folders and lists. A path that does not exist is kept, so its error can be shown.</param>
    /// <param name="recursive">Whether the subfolders are searched.</param>
    /// <returns>The paths of the documents, in order.</returns>
    public static IReadOnlyList<string> Expand(IEnumerable<string> inputs, bool recursive = true)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        return [.. inputs.SelectMany(input => TryReadList(input) is { } listed ? listed.SelectMany(path => ExpandPath(path, recursive)) : ExpandPath(input, recursive))
            .Select(Path.GetFullPath).Distinct(PathComparer)];
    }

    /// <summary>Reads the paths of a list: a JSON file, or a text with one path in each line.</summary>
    /// <param name="path">The path of the list.</param>
    /// <returns>The paths, that can be relative to the folder of the list.</returns>
    /// <exception cref="InvalidDataException">The file has no paths.</exception>
    public static IReadOnlyList<string> Read(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        IReadOnlyList<string>? paths;
        try
        {
            paths = IsJson(path) ? ReadJson(path)?.Paths : ReadLines(path);
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException(exception.Message, exception);
        }

        return paths is { Count: > 0 }
            ? Resolve(path, paths)
            : throw new InvalidDataException(Local.T("La lista no tiene rutas.", "The list has no paths."));
    }

    private static IEnumerable<string> ExpandPath(string path, bool recursive)
    {
        if (!Directory.Exists(path))
            return [path];
        var options = new EnumerationOptions { RecurseSubdirectories = recursive, IgnoreInaccessible = true };
        return Directory.EnumerateFiles(path, "*", options).Where(DocumentReader.IsSupported).Order(PathComparer);
    }

    // A JSON or a text can also be a document. It is a list only if it looks like one.
    private static List<string>? TryReadList(string path)
    {
        if (!File.Exists(path))
            return null;
        try
        {
            if (IsJson(path))
            {
                return ReadJson(path) is { Paths.Count: > 0 } list && Resolve(path, list.Paths) is var resolved && (list.IsDeclared || resolved.Any(Path.Exists))
                    ? resolved
                    : null;
            }

            if (Path.GetExtension(path).Equals(".txt", StringComparison.OrdinalIgnoreCase) && Path.GetFileName(path).Contains("list", StringComparison.OrdinalIgnoreCase))
                return Resolve(path, ReadLines(path)) is var lines && lines.Any(Path.Exists) ? lines : null;
        }
        catch (JsonException) { /* It is a damaged document, and reading it will say so. */ }
        return null;
    }

    private static bool IsJson(string path) => Path.GetExtension(path).Equals(".json", StringComparison.OrdinalIgnoreCase);

    private static string[] ReadLines(string path) =>
        [.. DocumentReader.Decode(File.ReadAllBytes(path)).ReplaceLineEndings("\n").Split('\n').Select(static line => line.Trim().Trim('"')).Where(static line => line.Length > 0)];

    private static (IReadOnlyList<string> Paths, bool IsDeclared)? ReadJson(string path)
    {
        using var document = JsonDocument.Parse(DocumentReader.Decode(File.ReadAllBytes(path)));
        var root = document.RootElement;
        if (root.ValueKind == JsonValueKind.Array)
            return ReadStrings(root) is { } items ? (items, false) : null;
        if (root.ValueKind != JsonValueKind.Object)
            return null;

        var paths = new List<string>();
        foreach (var property in root.EnumerateObject().Where(static property => property.Name is "files" or "paths"))
        {
            if (ReadStrings(property.Value) is not { } items)
                return null;
            paths.AddRange(items);
        }

        return (paths, true);
    }

    private static List<string>? ReadStrings(JsonElement element) =>
        element.ValueKind == JsonValueKind.Array && element.EnumerateArray().All(static item => item.ValueKind == JsonValueKind.String)
            ? [.. element.EnumerateArray().Select(static item => item.GetString()!).Where(static item => !string.IsNullOrWhiteSpace(item))]
            : null;

    // Beside the list first, and then in the current folder, as before.
    private static List<string> Resolve(string list, IReadOnlyList<string> paths)
    {
        var folder = Path.GetDirectoryName(Path.GetFullPath(list))!;
        return [.. paths.Select(path =>
        {
            var beside = Path.GetFullPath(path, folder);
            return Path.Exists(beside) || !Path.Exists(path) ? beside : Path.GetFullPath(path);
        })];
    }
}