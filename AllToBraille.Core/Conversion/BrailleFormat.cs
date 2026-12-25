namespace AllToBraille.Core.Conversion;

/// <summary>The files that can be created.</summary>
public enum BrailleFormat
{
    /// <summary>Braille ASCII (.brf), for embossers and Braille displays.</summary>
    Brf,

    /// <summary>Text with Unicode Braille characters.</summary>
    Unicode
}