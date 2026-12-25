using System.Globalization;

namespace AllToBraille.Core;

/// <summary>Chooses the texts in Spanish or in English, as the language of the system.</summary>
public static class Local
{
    private static readonly string[] LanguageVariables = ["LC_ALL", "LC_MESSAGES", "LANG"];
    private static bool? _isSpanishChosen;

    /// <summary>Gets whether the texts are in Spanish. Any other language uses English.</summary>
    public static bool IsSpanish => _isSpanishChosen ?? (CultureInfo.CurrentUICulture.Name is { Length: > 0 } name ? name : SystemLanguage).StartsWith("es", StringComparison.OrdinalIgnoreCase);

    // Without the ICU library there are no cultures in Linux, but the system still says its language.
    private static string SystemLanguage =>
        LanguageVariables.Select(Environment.GetEnvironmentVariable).FirstOrDefault(static value => !string.IsNullOrEmpty(value)) ?? string.Empty;

    /// <summary>Gets the text in the current language.</summary>
    /// <param name="spanish">The text in Spanish.</param>
    /// <param name="english">The text in English.</param>
    /// <returns>One of them.</returns>
    public static string T(string spanish, string english) => IsSpanish ? spanish : english;

    /// <summary>Uses the language that the user asked for.</summary>
    /// <param name="language">The language code, alone or with a region.</param>
    /// <returns><see langword="false"/> if it is neither Spanish nor English.</returns>
    public static bool TryUse(string? language)
    {
        var name = language?.Split('-', '_')[0].ToUpperInvariant() switch
        {
            "ES" => "es-ES",
            "EN" => "en-GB",
            _ => null
        };
        if (name is null)
            return false;
        _isSpanishChosen = name == "es-ES";
        CultureInfo culture;
        try
        {
            culture = CultureInfo.GetCultureInfo(name);
        }
        catch (CultureNotFoundException)
        {
            // There are no cultures without the ICU library, and the texts of the program do not need them.
            return true;
        }

        // The libraries choose their messages with it.
        CultureInfo.CurrentUICulture = CultureInfo.DefaultThreadCurrentUICulture = culture;
        return true;
    }
}