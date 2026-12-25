using System.Collections.Frozen;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace AllToBraille.Core.Braille;

/// <summary>Unified English Braille without contractions.</summary>
internal sealed partial class EnglishBraille(string source, BrailleWriter writer) : BrailleCode(source, writer)
{
    private const int ShortestPassage = 3;

    private static readonly string CapitalSign = BrailleWriter.Dots("6");
    private static readonly string CapitalTerminator = BrailleWriter.Dots("6-3");
    private static readonly string LetterSign = BrailleWriter.Dots("56");
    private static readonly string DecimalSign = BrailleWriter.Dots("256");
    private static readonly string CommaSign = BrailleWriter.Dots("2");
    private static readonly string NumericSpace = BrailleWriter.Dots("5");
    private static readonly string FractionLine = BrailleWriter.Dots("34");
    private static readonly string Apostrophe = BrailleWriter.Dots("3");
    private static readonly string OpeningQuote = BrailleWriter.Dots("236");
    private static readonly string ClosingQuote = BrailleWriter.Dots("356");
    private static readonly string Ligature = BrailleWriter.Dots("45-235");

    // Combining accents, which go before their letter.
    private static readonly FrozenDictionary<char, string> Accents = new Dictionary<char, string>
    {
        ['\u0300'] = "45-16", ['\u0301'] = "45-34", ['\u0302'] = "45-146", ['\u0303'] = "45-12456", ['\u0308'] = "45-25",
        ['\u0327'] = "45-12346", ['\u030A'] = "45-1246", ['\u030C'] = "45-346", ['\u0304'] = "4-36", ['\u0306'] = "4-346"
    }.ToFrozenDictionary(static pair => pair.Key, static pair => BrailleWriter.Dots(pair.Value));

    private static readonly FrozenDictionary<char, string> Signs = Table(
        ". 256 , 2 ; 23 : 25 … 256-256-256 ? 236 ! 235 ¿ 45-56-236 ¡ 45-56-235 “ 236 ” 356 „ 236 ‘ 6-236 ' 3 « 456-236 » 456-356 " +
        "( 5-126 ) 5-345 [ 46-126 ] 46-345 { 456-126 } 456-345 < 4-126 > 4-345 - 36 ‐ 36 ‑ 36 – 6-36 ‒ 6-36 — 6-36 ― 6-36 " +
        "− 5-36 + 5-235 ± 456-235 × 5-236 ÷ 5-34 = 5-2356 ≠ 5-2356-4-156 ≤ 456-4-126 ≥ 456-4-345 * 5-35 / 456-34 \\ 456-16 " +
        "% 46-356 & 4-12346 @ 4-1 # 456-1456 _ 46-36 | 456-1256 ~ 4-35 ^ 4-26 ` 46-16 € 4-15 $ 4-234 £ 4-123 ¥ 4-13456 ¢ 4-14 " +
        "° 45-245 ′ 2356 ″ 2356-2356 § 45-234 ¶ 45-1234 © 45-14 ® 45-1235 ™ 45-2345 • 456-256 · 4-16 † 4-6-1456 ‡ 4-6-12456");

    private readonly Dictionary<int, int> _passages = FindPassages(source);
    private int _passageEnd = -1;
    private bool _isSingleQuoteOpen;

    protected override string SuperscriptSign { get; } = BrailleWriter.Dots("56-35");

    protected override bool TryWriteSpecial()
    {
        // A decimal point can start a number.
        if (Current != '.' || !char.IsAsciiDigit(At(Position + 1)) || char.IsLetterOrDigit(At(Position - 1)) || At(Position - 1) == '.')
            return false;
        WriteNumber();
        return true;
    }

    protected override void WriteNumber()
    {
        var digitsEnd = EndOfDigits(Position);
        if (At(digitsEnd) == '⁄' && EndOfDigits(digitsEnd + 1) is var fractionEnd && fractionEnd > digitsEnd + 1)
        {
            WriteFraction(Source[Position..digitsEnd], Source[(digitsEnd + 1)..fractionEnd]);
            Position = fractionEnd;
            return;
        }

        Writer.Add(NumberSign);
        while (Position < Source.Length)
        {
            var current = Current;
            var digitFollows = char.IsAsciiDigit(At(Position + 1));
            if (char.IsAsciiDigit(current))
                Skip(() => Writer.Add(Digit(current)));
            else if (current == '.' && digitFollows)
                Skip(() => Writer.Add(DecimalSign));
            else if (current == ',' && digitFollows)
                Skip(() => Writer.Add(CommaSign));
            else if (IsFixedSpace(current) && IsThousandsGroup(Position + 1))
                Skip(() => Writer.Add(NumericSpace));
            else
                break;
        }

        // Without this sign, a letter from a to j after a number, or after its point or comma, would read as another digit.
        if (Current is '.' or ',' && ReadsAsDigit(Position + 1))
        {
            var sign = Current == '.' ? DecimalSign : CommaSign;
            Skip(() => Writer.Add(sign + LetterSign));
        }
        else if (ReadsAsDigit(Position))
            Writer.Add(LetterSign);
    }

    // Inside a passage a capital has no sign of its own that separates it from the number.
    private bool ReadsAsDigit(int index) => IsFirstSeries(index < _passageEnd ? char.ToLowerInvariant(At(index)) : At(index));

    protected override void AfterWriting()
    {
        if (_passageEnd < 0 || Position < _passageEnd)
            return;
        Writer.Add(CapitalTerminator);
        _passageEnd = -1;
    }

    protected override void WriteFraction(string numerator, string denominator) =>
        Writer.Add(NumberSign + Digits(numerator) + FractionLine + Digits(denominator));

    protected override void WriteWord(int end)
    {
        if (_passages.TryGetValue(Position, out var passageEnd))
        {
            Writer.Add(CapitalSign + CapitalSign + CapitalSign);
            _passageEnd = passageEnd;
        }

        while (Position < end)
        {
            var isInPassage = Position < _passageEnd;
            if (isInPassage || !char.IsUpper(Current))
            {
                WriteLetter(string.Empty);
                continue;
            }

            var capitalsEnd = Position;
            while (capitalsEnd < end && !char.IsLower(At(capitalsEnd)))
                capitalsEnd++;
            if (capitalsEnd - Position == 1)
            {
                WriteLetter(CapitalSign);
                continue;
            }

            WriteLetter(CapitalSign + CapitalSign);
            while (Position < capitalsEnd)
                WriteLetter(string.Empty);
            if (capitalsEnd < end)
                Writer.Add(CapitalTerminator);
        }
    }

    protected override bool TryWriteSign()
    {
        var current = Current;
        var previous = At(Position - 1);
        var next = At(Position + 1);
        switch (current)
        {
            case '"':
                return Write(IsOpening(previous) ? OpeningQuote : ClosingQuote);
            case '‘':
                _isSingleQuoteOpen = true;
                return Write(Signs[current]);
            case '’' when _isSingleQuoteOpen && !IsLetter(next):
                _isSingleQuoteOpen = false;
                return Write(CapitalSign + ClosingQuote);
            case '’':
                return Write(Apostrophe);

            // Between letters, or alone in the case of the question mark, these cells would read as a contraction.
            case ',' or ';' or ':' or '!' or '?' when IsLetter(previous) && IsLetter(next):
            case '?' when IsOpening(previous):
                return Write(LetterSign + Signs[current]);
            case '-' or '‐' when char.IsLetterOrDigit(previous) && char.IsLetterOrDigit(next):
                Write(Signs[current]);
                Writer.AllowBreak();
                return true;
            case 'º' or 'ª':
                Writer.ReportInexact(current.ToString());
                return Write(PlainLetter(current == 'º' ? 'o' : 'a')!);
            default:
                return Signs.TryGetValue(current, out var cells) && Write(cells);
        }
    }

    [GeneratedRegex(@"[^\s]+")]
    private static partial Regex Sequences();

    private static bool IsOpening(char previous) => previous == Nothing || char.IsWhiteSpace(previous) || "([{“‘—–".Contains(previous, StringComparison.Ordinal);

    // Three or more words in capitals share one sign at the start and another at the end, after the punctuation.
    private static Dictionary<int, int> FindPassages(string source)
    {
        var passages = new Dictionary<int, int>();
        int start = -1, end = -1, words = 0, previousEnd = 0;
        foreach (Match sequence in Sequences().Matches(source))
        {
            var isNewLine = source.AsSpan(previousEnd, sequence.Index - previousEnd).ContainsAny("\r\n\f");
            previousEnd = sequence.Index + sequence.Length;
            var letters = sequence.Value.Any(IsLetter);
            if (isNewLine || letters && sequence.Value.Any(static value => IsLetter(value) && !char.IsUpper(value)))
                Close();
            if (!letters || sequence.Value.Any(static value => IsLetter(value) && !char.IsUpper(value)))
                continue;

            if (words == 0)
                start = sequence.Index + sequence.Value.TakeWhile(static value => !IsLetter(value)).Count();
            words++;
            end = previousEnd;
        }

        Close();
        return passages;

        void Close()
        {
            if (words >= ShortestPassage)
                passages[start] = end;
            words = 0;
        }
    }

    // The capital sign goes before the accent, and the accent before its letter.
    private void WriteLetter(string capitals)
    {
        var original = Current;
        Position++;
        if (!IsLetter(original))
            return;

        var lower = char.ToLowerInvariant(original);
        if (capitals == CapitalSign && lower is ('æ' or 'œ'))
        {
            // Both letters are capitals.
            Writer.Add(CapitalSign + PlainLetter(lower == 'æ' ? 'a' : 'o') + CapitalSign + Ligature + PlainLetter('e'));
            return;
        }

        Writer.Add(capitals + (PlainLetter(lower) ?? Special(lower) ?? Accented(lower) ?? InexactLetter(lower, original)));
    }

    private static string? Special(char lower) => lower switch
    {
        'æ' => PlainLetter('a') + Ligature + PlainLetter('e'),
        'œ' => PlainLetter('o') + Ligature + PlainLetter('e'),
        'ß' => BrailleWriter.Dots("46-2346"),
        'ø' => BrailleWriter.Dots("4-16-135"),
        'ł' => BrailleWriter.Dots("4-16-123"),
        _ => null
    };

    private static string? Accented(char lower)
    {
        var parts = lower.ToString().Normalize(NormalizationForm.FormD);
        return parts.Length == 2 && PlainLetter(parts[0]) is { } letter && Accents.TryGetValue(parts[1], out var accent)
            ? accent + letter
            : null;
    }

    private bool Write(string cells)
    {
        Writer.Add(cells);
        Position++;
        return true;
    }
}