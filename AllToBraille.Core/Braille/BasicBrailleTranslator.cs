using System.Globalization;
using System.Text;

namespace AllToBraille.Core.Braille;

/// <summary>Translates text to uncontracted Braille for Spanish and English.</summary>
/// <remarks>
/// Spanish follows document B 2 (version 3, June 2023) of the Comisión Braille Española; English follows Unified
/// English Braille. The result is not certified.
/// </remarks>
public sealed class BasicBrailleTranslator : IBrailleTranslator
{
    /// <inheritdoc/>
    public BrailleText Translate(string text, BrailleOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(text);
        options ??= new BrailleOptions();
        options.Validate();

        var writer = new BrailleWriter();
        var source = Prepare(text);
        ReportLooseAccents(source, writer);
        BrailleCode code = options.IsEnglish ? new EnglishBraille(source, writer) : new SpanishBraille(source, writer);
        code.Translate();
        return new BrailleText(writer.Units, writer.InexactCharacters, options);
    }

    /// <summary>Translates text to Unicode Braille characters.</summary>
    /// <param name="text">Text to translate.</param>
    /// <param name="options">Optional translation settings.</param>
    /// <returns>The translated Unicode Braille text.</returns>
    public string TranslateToUnicode(string text, BrailleOptions? options = null) => Translate(text, options).ToUnicode();

    /// <summary>Translates text to Braille ASCII output.</summary>
    /// <param name="text">Text to translate.</param>
    /// <param name="options">Optional translation settings.</param>
    /// <returns>The translated BRF text.</returns>
    public string TranslateToBrf(string text, BrailleOptions? options = null) => Translate(text, options).ToBrf();

    // Accents are joined to their letter, and the joined letters that PDF files use are separated.
    private static string Prepare(string text)
    {
        var source = new StringBuilder(text.Length);
        foreach (var rune in text.EnumerateRunes())
        {
            _ = rune.Value switch
            {
                0xFB00 => source.Append("ff"),
                0xFB01 => source.Append("fi"),
                0xFB02 => source.Append("fl"),
                0xFB03 => source.Append("ffi"),
                0xFB04 => source.Append("ffl"),
                0xFB05 or 0xFB06 => source.Append("st"),
                0x212A => source.Append('K'),
                0x212B => source.Append('Å'),
                _ => source.Append(rune)
            };
        }

        return LatinAccents.Join(source.ToString());
    }

    // An accent that no letter could take is not written, so it must be said. Variation selectors only choose a drawing.
    private static void ReportLooseAccents(string source, BrailleWriter writer)
    {
        foreach (var mark in source.Where(static value => value is not (>= '\uFE00' and <= '\uFE0F') && char.GetUnicodeCategory(value) == UnicodeCategory.NonSpacingMark))
            writer.ReportInexact("◌" + mark);
    }
}