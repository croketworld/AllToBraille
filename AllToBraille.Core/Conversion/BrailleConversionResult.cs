namespace AllToBraille.Core.Conversion;

/// <summary>What happened with one document.</summary>
/// <param name="Input">The path of the document.</param>
/// <param name="Output">The path of the file created, if any.</param>
/// <param name="Error">Why it could not be converted, if it failed.</param>
/// <param name="InexactCharacters">The characters without a Braille sign of their own.</param>
/// <param name="PagesWithoutText">How many pages of a PDF are only an image, usually scanned.</param>
public sealed record BrailleConversionResult(string Input, string? Output, string? Error, IReadOnlyList<string> InexactCharacters, int PagesWithoutText = 0)
{
    /// <summary>Gets whether the file was created.</summary>
    public bool Succeeded => Error is null;
}