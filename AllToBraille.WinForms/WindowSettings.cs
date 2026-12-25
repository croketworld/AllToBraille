using System.Text.Json;
using AllToBraille.Core.Braille;
using AllToBraille.Core.Conversion;

namespace AllToBraille.WinForms;

/// <summary>What the window remembers from one time to the next.</summary>
internal sealed record WindowSettings
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    /// <summary>Gets the language of the window; <see langword="null"/> uses that of Windows.</summary>
    public string? InterfaceLanguage { get; init; }

    public string DocumentLanguage { get; init; } = "es";
    public BrailleFormat Format { get; init; }
    public int CellsPerLine { get; init; } = BrailleOptions.DefaultCellsPerLine;
    public int LinesPerPage { get; init; } = BrailleOptions.DefaultLinesPerPage;
    public string OutputDirectory { get; init; } = string.Empty;
    public bool Overwrite { get; init; }
    public bool Recursive { get; init; } = true;

    public static string DefaultPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CroketWorld", "AllToBraille", "window.json");

    /// <summary>Reads the settings. A missing or damaged file gives the initial ones.</summary>
    public static WindowSettings Load(string path)
    {
        try
        {
            return JsonSerializer.Deserialize<WindowSettings>(File.ReadAllBytes(path), Json) ?? new WindowSettings();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return new WindowSettings();
        }
    }

    /// <summary>Saves the settings. The program can go on without them.</summary>
    public bool TrySave(string path)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, JsonSerializer.Serialize(this, Json));
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}