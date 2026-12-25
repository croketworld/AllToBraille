namespace AllToBraille.Core.Braille;

/// <summary>A text already translated to Braille.</summary>
public sealed class BrailleText
{
    private const int UnicodeOffset = 0x2800;

    // Braille ASCII (BRF): the index is the dot pattern, from 0 to 63.
    private const string BrailleAscii = " A1B'K2L@CIF/MSP\"E3H9O6R^DJG>NTQ,*5<-U8V.%[$+X!&;:4\\0Z7(_?W]#Y)=";

    private readonly IReadOnlyList<BrailleUnit> _units;
    private readonly BrailleOptions _options;

    internal BrailleText(IReadOnlyList<BrailleUnit> units, IReadOnlyList<string> inexactCharacters, BrailleOptions options)
    {
        _units = units;
        _options = options;
        InexactCharacters = inexactCharacters;
    }

    /// <summary>Gets the characters without a sign of their own: they lose their accent or become a blank cell.</summary>
    public IReadOnlyList<string> InexactCharacters { get; }

    /// <summary>Writes the translation with Unicode Braille characters.</summary>
    /// <returns>The Unicode Braille text.</returns>
    public string ToUnicode() => BrailleLayout.Write(_units, _options, static dots => (char)(UnicodeOffset + dots));

    /// <summary>Writes the translation as Braille ASCII, the content of a BRF file.</summary>
    /// <returns>The BRF text.</returns>
    public string ToBrf() => BrailleLayout.Write(_units, _options, static dots => BrailleAscii[dots]);
}