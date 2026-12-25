using System.Collections.Frozen;
using System.Globalization;
using System.Text;

namespace AllToBraille.Core.Braille;

/// <summary>What the Braille codes of all the languages share: letters, digits, blanks and the walk through the text.</summary>
/// <param name="source">Text to translate, with its accents joined to their letters.</param>
/// <param name="writer">Receives the translation.</param>
internal abstract class BrailleCode(string source, BrailleWriter writer)
{
    protected const char Nothing = '\0';

    private const string SuperscriptDigits = "⁰¹²³⁴⁵⁶⁷⁸⁹";

    private static readonly FrozenDictionary<char, string> Letters = Table(
        "a 1 b 12 c 14 d 145 e 15 f 124 g 1245 h 125 i 24 j 245 k 13 l 123 m 134 n 1345 o 135 p 1234 q 12345 r 1235 " +
        "s 234 t 2345 u 136 v 1236 w 2456 x 1346 y 13456 z 1356");

    private static readonly FrozenDictionary<char, (string Numerator, string Denominator)> Fractions = new Dictionary<char, (string, string)>
    {
        ['½'] = ("1", "2"), ['⅓'] = ("1", "3"), ['⅔'] = ("2", "3"), ['¼'] = ("1", "4"), ['¾'] = ("3", "4"), ['⅕'] = ("1", "5"),
        ['⅖'] = ("2", "5"), ['⅗'] = ("3", "5"), ['⅘'] = ("4", "5"), ['⅙'] = ("1", "6"), ['⅚'] = ("5", "6"), ['⅐'] = ("1", "7"),
        ['⅛'] = ("1", "8"), ['⅜'] = ("3", "8"), ['⅝'] = ("5", "8"), ['⅞'] = ("7", "8"), ['⅑'] = ("1", "9"), ['⅒'] = ("1", "10")
    }.ToFrozenDictionary();

    // Letters that Unicode does not divide into a letter and an accent.
    private static readonly FrozenDictionary<char, string> PlainLetters = new Dictionary<char, string>
    {
        ['æ'] = "ae", ['œ'] = "oe", ['ß'] = "ss", ['ø'] = "o", ['ł'] = "l", ['đ'] = "d", ['ð'] = "d", ['þ'] = "th", ['ı'] = "i"
    }.ToFrozenDictionary();

    protected static readonly string NumberSign = BrailleWriter.Dots("3456");

    protected string Source { get; } = source;

    protected BrailleWriter Writer { get; } = writer;

    /// <summary>Gets or sets the position of the next character to translate.</summary>
    protected int Position { get; set; }

    protected char Current => At(Position);

    internal void Translate()
    {
        while (Position < Source.Length)
        {
            WriteNext(Current);
            AfterWriting();
        }
    }

    /// <summary>Does what is needed after each part of the text, such as closing a passage.</summary>
    protected virtual void AfterWriting()
    {
    }

    /// <summary>Reads pairs of a sign and its dots, divided by blanks.</summary>
    protected static FrozenDictionary<char, string> Table(string pairs)
    {
        var items = pairs.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return items.Chunk(2).ToFrozenDictionary(static pair => pair[0].Single(), static pair => BrailleWriter.Dots(pair[1]));
    }

    protected char At(int index) => index >= 0 && index < Source.Length ? Source[index] : Nothing;

    // These two count as letters in Unicode, but they are marks for ordinal numbers.
    protected static bool IsLetter(char value) => char.IsLetter(value) && value is not ('º' or 'ª');

    protected static bool IsFixedSpace(char value) => value is '\u00A0' or '\u202F' or '\u2007';

    protected static string Digit(char digit) => Letters["jabcdefghi"[digit - '0']];

    protected static string Digits(string digits) => string.Concat(digits.Select(Digit));

    protected static bool IsFirstSeries(char letter) => letter is >= 'a' and <= 'j';

    protected static string? PlainLetter(char lower) => Letters.GetValueOrDefault(lower);

    protected int EndOfWord(int start)
    {
        while (IsLetter(At(start)) || char.GetUnicodeCategory(At(start)) == UnicodeCategory.NonSpacingMark)
            start++;
        return start;
    }

    protected int EndOfDigits(int start)
    {
        while (char.IsAsciiDigit(At(start)))
            start++;
        return start;
    }

    /// <summary>Gives the plain letters of one with a foreign accent, or null if it is not a Latin letter.</summary>
    protected static string? WithoutAccents(char lower)
    {
        if (PlainLetters.TryGetValue(lower, out var plain))
            return plain;
        if (LatinAccents.TrySeparate(lower, out var letter, out _))
            return WithoutAccents(letter);
        return Letters.ContainsKey(lower) ? lower.ToString() : null;
    }

    /// <summary>Gives the cells of a letter without a sign of its own, and reports it.</summary>
    protected string InexactLetter(char lower, char original)
    {
        Writer.ReportInexact(original.ToString());
        return WithoutAccents(lower) is { } plain ? string.Concat(plain.Select(static letter => Letters[letter])) : "\0";
    }

    /// <summary>Tells whether the digits at a position are a group of thousands that follows a blank.</summary>
    protected bool IsThousandsGroup(int start) => EndOfDigits(start) == start + 3;

    /// <summary>Translates what does not follow the general walk, such as a web address.</summary>
    /// <returns>Whether something was translated.</returns>
    protected abstract bool TryWriteSpecial();

    protected abstract void WriteNumber();

    protected abstract void WriteWord(int end);

    protected abstract void WriteFraction(string numerator, string denominator);

    protected abstract string SuperscriptSign { get; }

    /// <summary>Translates the sign at the current position and moves past it.</summary>
    /// <returns><see langword="false"/> if the sign is not known.</returns>
    protected abstract bool TryWriteSign();

    protected void Skip(Action write)
    {
        write();
        Position++;
    }

    private void WriteNext(char current)
    {
        if (current is '\r' or '\n')
            WriteLineBreak();
        else if (current == '\f')
            Skip(Writer.AddPageBreak);
        else if (IsFixedSpace(current))
            Skip(Writer.AddFixedSpace);
        else if (char.IsWhiteSpace(current))
            Skip(Writer.AddSpace);
        else if (IsIgnorable(current))
            Position++;
        else if (TryWriteSpecial())
            return;
        else if (char.IsAsciiDigit(current))
            WriteNumber();
        else if (Fractions.TryGetValue(current, out var fraction))
            Skip(() => WriteFraction(fraction.Numerator, fraction.Denominator));
        else if (SuperscriptDigits.Contains(current, StringComparison.Ordinal))
            WriteSuperscript();
        else if (IsLetter(current))
            WriteWord(EndOfWord(Position));
        else
            WriteSignOrBlank();
    }

    private void WriteSuperscript()
    {
        var digits = new StringBuilder();
        for (; SuperscriptDigits.IndexOf(Current, StringComparison.Ordinal) is >= 0 and var value; Position++)
            digits.Append((char)('0' + value));
        Writer.Add(SuperscriptSign + NumberSign + Digits(digits.ToString()));
    }

    private void WriteLineBreak()
    {
        var length = Current == '\r' && At(Position + 1) == '\n' ? 2 : 1;
        Writer.AddLineBreak(Source.Substring(Position, length));
        Position += length;
    }

    private void WriteSignOrBlank()
    {
        if (TryWriteSign())
            return;

        // An emoji may join several characters; it takes a single blank.
        var symbol = StringInfo.GetNextTextElement(Source, Position);
        Writer.ReportInexact(symbol);
        Writer.Add("\0");
        Position += symbol.Length;
    }

    // Marks that say nothing to the reader: soft hyphens, joiners, byte order marks and the like.
    private static bool IsIgnorable(char value) =>
        char.GetUnicodeCategory(value) is UnicodeCategory.Format or UnicodeCategory.Control or UnicodeCategory.NonSpacingMark;
}