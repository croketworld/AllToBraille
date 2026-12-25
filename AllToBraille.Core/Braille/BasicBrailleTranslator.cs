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
            if (rune.Value is >= 0xFB00 and <= 0xFB06)
                source.Append(rune.ToString().Normalize(NormalizationForm.FormKC));
            else
                source.Append(rune);
        }

        return source.ToString().Normalize(NormalizationForm.FormC);
    }
}