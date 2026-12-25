namespace AllToBraille.Core.Braille;

/// <summary>Defines the translation of text to Braille.</summary>
public interface IBrailleTranslator
{
    /// <summary>Translates text to Braille.</summary>
    /// <param name="text">Text to translate.</param>
    /// <param name="options">Optional translation settings.</param>
    /// <returns>The translation, which can be written as BRF or as Unicode Braille.</returns>
    BrailleText Translate(string text, BrailleOptions? options = null);

    /// <summary>Translates text to Unicode Braille characters.</summary>
    /// <param name="text">Text to translate.</param>
    /// <param name="options">Optional translation settings.</param>
    /// <returns>The translated Unicode Braille text.</returns>
    string TranslateToUnicode(string text, BrailleOptions? options = null) => Translate(text, options).ToUnicode();

    /// <summary>Translates text to Braille ASCII output.</summary>
    /// <param name="text">Text to translate.</param>
    /// <param name="options">Optional translation settings.</param>
    /// <returns>The translated BRF text.</returns>
    string TranslateToBrf(string text, BrailleOptions? options = null) => Translate(text, options).ToBrf();
}