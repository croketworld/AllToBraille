using AllToBraille.Core.Braille;

namespace AllToBraille.Core.Conversion;

/// <summary>How the documents are converted and where they are saved.</summary>
public sealed record BrailleConversionOptions
{
    /// <summary>Gets the file to create.</summary>
    public BrailleFormat Format { get; init; }

    /// <summary>Gets the language of the documents: <c>es</c> or <c>en</c>.</summary>
    public string Language { get; init; } = "es";

    /// <summary>Gets the Braille grade; only 1 is available.</summary>
    public int Grade { get; init; } = BrailleOptions.UncontractedGrade;

    /// <summary>Gets the cells in a line of a BRF file; zero keeps the lines of the text.</summary>
    public int CellsPerLine { get; init; } = BrailleOptions.DefaultCellsPerLine;

    /// <summary>Gets the lines in a page of a BRF file; zero does not divide it into pages.</summary>
    public int LinesPerPage { get; init; } = BrailleOptions.DefaultLinesPerPage;

    /// <summary>Gets the output folder; <see langword="null"/> saves each result beside its document.</summary>
    public string? OutputDirectory { get; init; }

    /// <summary>Gets whether a file that already exists is replaced.</summary>
    public bool Overwrite { get; init; }

    /// <summary>Gets whether the subfolders are searched.</summary>
    public bool Recursive { get; init; } = true;

    internal BrailleOptions Braille => Format == BrailleFormat.Brf
        ? new BrailleOptions { Language = Language, Grade = Grade, CellsPerLine = CellsPerLine, LinesPerPage = LinesPerPage }
        : new BrailleOptions { Language = Language, Grade = Grade };
}