using System.Globalization;

namespace AllToBraille.Core;

/// <summary>Chooses the texts in Spanish or in English, as the language of the system.</summary>
public static class Local
{
    /// <summary>Gets whether the texts are in Spanish. Any other language uses English.</summary>
    public static bool IsSpanish => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "es";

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
        CultureInfo.CurrentUICulture = CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo(name);
        return true;
    }
}