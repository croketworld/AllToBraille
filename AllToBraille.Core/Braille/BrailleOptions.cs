namespace AllToBraille.Core.Braille;

/// <summary>Specifies the language and the page size of a Braille translation.</summary>
public sealed record BrailleOptions
{
    /// <summary>The usual number of cells in a line of an embosser.</summary>
    public const int DefaultCellsPerLine = 40;

    /// <summary>The usual number of lines in a page of an embosser.</summary>
    public const int DefaultLinesPerPage = 25;

    /// <summary>The narrowest line that can be asked for.</summary>
    public const int MinimumCellsPerLine = 12;

    /// <summary>The only grade available: uncontracted Braille.</summary>
    public const int UncontractedGrade = 1;

    /// <summary>Gets the language of the text: <c>es</c> or <c>en</c>, alone or with a region.</summary>
    public string Language { get; init; } = "es";

    /// <summary>Gets the Braille grade. Only uncontracted Braille (1) is available.</summary>
    public int Grade { get; init; } = UncontractedGrade;

    /// <summary>Gets the cells in a line; zero keeps the lines of the text.</summary>
    public int CellsPerLine { get; init; }

    /// <summary>Gets the lines in a page; zero does not divide the text into pages.</summary>
    public int LinesPerPage { get; init; }

    /// <summary>Tells whether there are Braille signs for a language.</summary>
    /// <param name="language">The language code.</param>
    /// <returns><see langword="true"/> for Spanish and English.</returns>
    public static bool IsSupportedLanguage(string? language) =>
        language?.Split('-', '_')[0].ToUpperInvariant() is "ES" or "EN";

    internal bool IsEnglish => Language.Split('-', '_')[0].Equals("en", StringComparison.OrdinalIgnoreCase);

    internal void Validate()
    {
        if (!IsSupportedLanguage(Language))
            throw new ArgumentException(Local.T($"No hay braille para el idioma «{Language}». Usa es o en.", $"There is no Braille for the language '{Language}'. Use es or en."));
        if (Grade != UncontractedGrade)
            throw new ArgumentException(Local.T($"El grado {Grade} no está disponible. Solo hay braille sin contracciones: 1.", $"Grade {Grade} is not available. There is only uncontracted Braille: 1."));
        if (CellsPerLine != 0 && CellsPerLine < MinimumCellsPerLine)
            throw new ArgumentException(Local.T($"Una línea necesita al menos {MinimumCellsPerLine} celdas, o 0 para no ajustarla.", $"A line needs at least {MinimumCellsPerLine} cells, or 0 not to fit it."));
        if (LinesPerPage < 0)
            throw new ArgumentException(Local.T("Las líneas de una página no pueden ser negativas.", "The lines in a page cannot be negative."));
    }
}