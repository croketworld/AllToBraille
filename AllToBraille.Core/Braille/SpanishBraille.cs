using System.Collections.Frozen;
using System.Text.RegularExpressions;

namespace AllToBraille.Core.Braille;

/// <summary>Spanish Braille, after document B 2 (version 3) of the Comisión Braille Española.</summary>
internal sealed partial class SpanishBraille(string source, BrailleWriter writer) : BrailleCode(source, writer)
{
    private const int ShortestLongRomanNumber = 4;
    private const int LongestQuote = 2000;

    private static readonly string CapitalSign = BrailleWriter.Dots("46");
    private static readonly string LetterSign = BrailleWriter.Dots("5");
    private static readonly string ForeignLetterSign = BrailleWriter.Dots("6");
    private static readonly string DecimalSign = BrailleWriter.Dots("2");
    private static readonly string ThousandsSign = BrailleWriter.Dots("3");
    private static readonly string TimeSign = BrailleWriter.Dots("5-2");
    private static readonly string DegreeSign = BrailleWriter.Dots("356");
    private static readonly string MinuteSign = BrailleWriter.Dots("1256");
    private static readonly string AddressMark = BrailleWriter.Dots("35");
    private static readonly string AccentSignInAddress = BrailleWriter.Dots("56");
    private static readonly string InnerQuote = BrailleWriter.Dots("6-236");
    private static readonly string Apostrophe = BrailleWriter.Dots("3");
    private static readonly string LetterA = BrailleWriter.Dots("1");
    private static readonly string LetterO = BrailleWriter.Dots("135");
    private static readonly string LetterR = BrailleWriter.Dots("1235");

    // The grave accents are those of Catalan and Valencian in the same document.
    private static readonly FrozenDictionary<char, string> OwnLetters = Table(
        "á 12356 é 2346 í 34 ó 346 ú 23456 ü 1256 ñ 12456 ç 12346 à 12356 è 2346 ì 34 ò 346 ù 23456");

    private static readonly FrozenDictionary<char, string> Signs = Table(
        ". 3 , 2 ; 23 : 25 … 3-3-3 ¿ 26 ? 26 ¡ 235 ! 235 « 236 » 236 “ 236 ” 236 „ 236 \" 236 ‹ 6-236 › 6-236 ‘ 6-236 ‚ 6-236 " +
        "( 126 ) 345 [ 12356 ] 23456 { 5-123 } 456-2 - 36 ‐ 36 ‑ 36 – 36 − 36 ‒ 36 — 36-36 ― 36-36 • 25-25 * 35 / 6-2 ⁄ 256 " +
        "\\ 5-3 < 5-13 > 46-2 + 235 ± 235-25-36 × 236 ÷ 5-2 = 2356 % 456-356 ‰ 456-356-356 & 6-12346 @ 5 † 5-1235 § 346 ¶ 146 " +
        "© 126-46-14-345 ® 126-46-1235-345 ℗ 126-46-1234-345 ™ 126-46-2345-46-134-345 ℠ 126-46-234-46-134-345 " +
        "€ 456-15 $ 456-234 ¥ 456-13456 ₡ 456-14 ₿ 456-12 ¢ 45-14 £ 5-2346 ° 356 ′ 1256 ″ 1256-1256");

    private static readonly FrozenDictionary<char, string> AddressSigns = Table(
        ". 3 @ 5 / 34 : 25 ? 26 = 2356 & 12346 # 3456 % 456 + 235 - 36 _ 6 , 2 ; 23 ! 235 * 35 ( 56-126 ) 345 ' 3 " +
        "1 16 2 126 3 146 4 1456 5 156 6 1246 7 12456 8 1256 9 246 0 346");

    private readonly Dictionary<int, Match> _addresses = Addresses().Matches(source).ToDictionary(static match => match.Index);

    protected override string SuperscriptSign { get; } = BrailleWriter.Dots("16");

    protected override bool TryWriteSpecial()
    {
        if (_addresses.TryGetValue(Position, out var address))
        {
            WriteAddress(address.Value);
            return true;
        }

        // The full stops of an acronym are not written.
        if (IsLetter(Current) && !IsLetter(At(Position - 1)) && AcronymWithStops().Match(Source, Position) is { Success: true } acronym)
        {
            foreach (var letter in acronym.Value.Where(IsLetter))
                Writer.Add(CapitalSign + Letter(letter));
            Position += acronym.Length;
            return true;
        }

        // Hours and years have a short form of their own (chapter 12).
        if (Current is 'a' or 'p' or 'd' && !IsLetter(At(Position - 1)) && HourOrEra().Match(Source, Position) is { Success: true } mark)
        {
            Writer.Add(Letter(Current) + (mark.Groups[1].Success ? Signs['.'] + Letter('m') + Signs['.'] : CapitalSign + Letter('c')));
            Position += mark.Length;
            return true;
        }

        // A telephone number with its country is written without blanks, in two parts.
        if (Current == '+' && InternationalPhone().Match(Source, Position) is { Success: true } phone)
        {
            Writer.Add(Signs['+'] + NumberSign + Digits(phone.Groups[1].Value) + NumberSign + Digits(string.Concat(phone.Groups[2].Value.Where(char.IsAsciiDigit))));
            Position += phone.Length;
            return true;
        }

        return false;
    }

    protected override void WriteNumber()
    {
        if (TryWriteOrdinal() || TryWriteWrittenFraction() || TryWriteDecimal())
            return;

        Writer.Add(NumberSign);
        ContinueNumber();
    }

    private void ContinueNumber()
    {
        while (Position < Source.Length)
        {
            var current = Current;
            var digitFollows = char.IsAsciiDigit(At(Position + 1));
            if (char.IsAsciiDigit(current))
                Skip(() => Writer.Add(Digit(current)));
            else if (current == '.' && digitFollows || IsFixedSpace(current) && IsThousandsGroup(Position + 1))
                Skip(() => Writer.Add(ThousandsSign));
            else if (current == ',' && digitFollows)
                Skip(() => Writer.Add(DecimalSign));
            else if (current == ':' && digitFollows)
                Skip(() => Writer.Add(TimeSign + NumberSign));
            else if (IsLetter(current) && TryWriteLettersAmongDigits())
                continue;
            else
                return;
        }
    }

    protected override void WriteWord(int end)
    {
        // In a code such as b1d4, the number sign goes first and each letter that reads as a digit has its own sign.
        var startsCode = char.IsAsciiDigit(At(end)) && Source[Position..end].All(IsFirstSeries);
        if (startsCode)
            Writer.Add(NumberSign);
        WriteLetters(end, afterNumber: startsCode);
        if (startsCode)
            ContinueNumber();
    }

    protected override void WriteFraction(string numerator, string denominator) =>
        Writer.Add(NumberSign + Digits(numerator) + Lowered(denominator));

    protected override bool TryWriteSign()
    {
        var current = Current;
        var next = At(Position + 1);
        var previous = At(Position - 1);
        switch (current)
        {
            case '/' when next == '/':
                return WritePair("6-26-2");
            case '\\' when next == '\\':
                return WritePair("5-35-3");
            case '|' when next == '|':
                return WritePair("456-123");
            case '|':
                Skip(() => Writer.AddBeforeFreeColumn(BrailleWriter.Dots("456")));
                return true;
            case '·' when previous is 'l' or 'L' && next is 'l' or 'L':
                return Write(LetterSign);
            case '·':
                Skip(() => Writer.AddBeforeFreeColumn(BrailleWriter.Dots("6")));
                return true;
            case 'ª':
                return Write(LetterA);
            case 'º':
                return Write(char.IsAsciiDigit(previous) || IsTemperatureScale() ? DegreeSign : LetterO);
            case '\'' or '’' when IsAfterDegrees('°', 'º'):
                return Write(MinuteSign);
            case '"' or '”' when IsAfterDegrees('\'', '’', '′'):
                return Write(MinuteSign + MinuteSign);
            case '"' or '”' when char.IsAsciiDigit(previous) && !IsInsideQuotes():
                return Write(MinuteSign + MinuteSign);
            case '\'' or '’':
                return Write(IsApostrophe(previous, next) ? Apostrophe : InnerQuote);
            case '-' or '‐' when char.IsLetterOrDigit(previous) && char.IsLetterOrDigit(next):
                Write(Signs[current]);
                Writer.AllowBreak();
                return true;
            default:
                return Signs.TryGetValue(current, out var cells) && Write(cells);
        }
    }

    [GeneratedRegex(@"(?:https?://|www\.)[^\s<>""«»“”]*[^\s<>""«»“”.,;:!?)\]'’…]|[\w.+-]*\w@\w[\w-]*(?:\.[\w-]*\w)+|(?<![\w&#])#\w+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Addresses();

    [GeneratedRegex(@"\G(?:\p{Lu}\.){3,}(?!\p{L})")]
    private static partial Regex AcronymWithStops();

    [GeneratedRegex(@"\G(?:[ap]\.[ \u00A0\u202F]?(m)\.|[ad]\.[ \u00A0\u202F]?C\.)(?!\p{L})")]
    private static partial Regex HourOrEra();

    [GeneratedRegex(@"\G([0-9]+)\.?(?:([ºª])(?!\s?[CF]\b)|(er)(?!\p{L}))")]
    private static partial Regex Ordinal();

    // Not dates, versions, times such as 18.30 h, thousands or minutes and seconds.
    [GeneratedRegex(@"(?<![\w.,:/°º'’-])\G([0-9]+)[.'’]([0-9]{1,2}|[0-9]{4,})(?![\w/'’""”]|[.,:-][0-9]|\s?h\b)")]
    private static partial Regex DecimalWithOtherSign();

    [GeneratedRegex(@"\G\+([0-9]{1,3})((?:[ \u00A0\u202F.-][0-9]{2,}){2,})(?!\w)")]
    private static partial Regex InternationalPhone();

    [GeneratedRegex(@"\G([0-9]+)⁄([0-9]+)")]
    private static partial Regex WrittenFraction();

    [GeneratedRegex("^M{0,3}(?:CM|CD|D?C{0,3})(?:XC|XL|L?X{0,3})(?:IX|IV|V?I{0,3})$")]
    private static partial Regex RomanNumber();

    // Digits in low position move every dot one row down.
    private static string Lowered(string digits) => string.Concat(digits.Select(static digit =>
    {
        var cell = Digit(digit)[0];
        return (char)((cell & 0b011011) << 1);
    }));

    // Short ones with other letters, such as CD or MIX, are more likely to be words or acronyms.
    private static bool IsRomanNumber(string word) =>
        RomanNumber().IsMatch(word) && (word.Length >= ShortestLongRomanNumber || word.All(static letter => letter is 'I' or 'V' or 'X'));

    private static bool IsApostrophe(char previous, char next) =>
        char.IsLetterOrDigit(previous) ? char.IsLetterOrDigit(next) : char.IsAsciiDigit(next);

    private bool TryWriteOrdinal()
    {
        var ordinal = Ordinal().Match(Source, Position);
        if (!ordinal.Success)
            return false;
        var ending = ordinal.Groups[3].Success ? LetterR : ordinal.Groups[2].Value == "º" ? LetterO : LetterA;
        Writer.Add(NumberSign + Lowered(ordinal.Groups[1].Value) + ending);
        Position += ordinal.Length;
        return true;
    }

    // The decimal sign is the same whether the text has a comma, a full stop or an apostrophe.
    private bool TryWriteDecimal()
    {
        var number = DecimalWithOtherSign().Match(Source, Position);
        if (!number.Success || number.Value.Contains('.', StringComparison.Ordinal) && IsSectionNumber(Position, Position + number.Length))
            return false;
        Writer.Add(NumberSign + Digits(number.Groups[1].Value) + DecimalSign + Digits(number.Groups[2].Value));
        Position += number.Length;
        return true;
    }

    // In "8.2 Title", at the start of a line, the full stop divides two numbers.
    private bool IsSectionNumber(int start, int end)
    {
        while (At(start - 1) is ' ' or '\t')
            start--;
        if (At(start - 1) is not (Nothing or '\n' or '\r' or '\f') || At(end) is not (' ' or '\t'))
            return false;
        while (At(end) is ' ' or '\t')
            end++;
        return char.IsUpper(At(end));
    }

    private bool TryWriteWrittenFraction()
    {
        var fraction = WrittenFraction().Match(Source, Position);
        if (!fraction.Success)
            return false;
        WriteFraction(fraction.Groups[1].Value, fraction.Groups[2].Value);
        Position += fraction.Length;
        return true;
    }

    // Letters from a to j read as digits here, so each one needs its own sign. With only those letters, the number goes on.
    private bool TryWriteLettersAmongDigits()
    {
        var end = EndOfWord(Position);
        var numberGoesOn = char.IsAsciiDigit(At(end)) && Source[Position..end].All(IsFirstSeries);
        WriteLetters(end, afterNumber: true);
        return numberGoesOn;
    }

    private void WriteLetters(int end, bool afterNumber)
    {
        var word = Source[Position..end];
        var isAllCapitals = word.Count(char.IsUpper) > 1 && !word.Any(char.IsLower);
        if (isAllCapitals)
        {
            var sign = IsRomanNumber(word) ? CapitalSign : CapitalSign + CapitalSign;
            Writer.Add(sign + Letter(word[0]));
            Position++;
        }

        for (; Position < end; Position++)
        {
            var current = Current;
            if (!IsLetter(current))
                continue;
            if (!isAllCapitals && char.IsUpper(current))
                Writer.Add(CapitalSign + Letter(current));
            else if (afterNumber && IsFirstSeries(current))
                Writer.Add(LetterSign + Letter(current));
            else
                Writer.Add(Letter(current));
        }
    }

    private string Letter(char letter, bool isInAddress = false)
    {
        var lower = char.ToLowerInvariant(letter);
        if ((PlainLetter(lower) ?? OwnLetters.GetValueOrDefault(lower)) is { } own)
            return own;
        var plain = InexactLetter(lower, letter);
        return isInAddress || plain == "\0" ? plain : ForeignLetterSign + plain;
    }

    private void WriteAddress(string address)
    {
        var end = Position + address.Length;
        var isTag = address[0] == '#';
        var needsMarks = !isTag && !IsAloneInLine(Position, end);
        if (address.IndexOf("://", StringComparison.Ordinal) is > 0 and var protocol)
            Position += protocol + 3;

        if (needsMarks)
            Writer.Add(AddressMark, BrailleUnitKind.AddressCells);
        for (var start = Position; Position < end; Position++)
        {
            if (Position > start && !isTag && Current is '/' or '.' or '@')
                Writer.AllowBreak();
            Writer.Add(AddressCells(Current), BrailleUnitKind.AddressCells);
        }

        if (needsMarks)
            Writer.Add(AddressMark, BrailleUnitKind.AddressCells);
    }

    private string AddressCells(char value)
    {
        if (AddressSigns.TryGetValue(value, out var cells))
            return cells;
        if (IsLetter(value))
            return (char.IsUpper(value) ? CapitalSign : string.Empty) + (char.IsAscii(value) ? string.Empty : AccentSignInAddress) + Letter(value, isInAddress: true);

        Writer.ReportInexact(value.ToString());
        return "\0";
    }

    private bool IsAloneInLine(int start, int end)
    {
        while (At(start - 1) is ' ' or '\t')
            start--;
        while (At(end) is ' ' or '\t')
            end++;
        return At(start - 1) is Nothing or '\n' or '\r' or '\f' && At(end) is Nothing or '\n' or '\r' or '\f';
    }

    private bool IsTemperatureScale() => At(Position + 1) is 'C' or 'F' && !IsLetter(At(Position + 2));

    // Looks for the degrees in 9°18’ or the minutes in 9°18’27”.
    private bool IsAfterDegrees(params ReadOnlySpan<char> marks)
    {
        var index = Position - 1;
        if (!char.IsAsciiDigit(At(index)))
            return false;
        while (char.IsAsciiDigit(At(index)) || At(index) is ',' or '.' or ' ')
            index--;
        return marks.Contains(At(index)) && char.IsAsciiDigit(At(index - 1));
    }

    // Tells the inches of 7" from the end of "tengo 7". It looks back in the same paragraph.
    private bool IsInsideQuotes()
    {
        var start = Position;
        while (start > 0 && Position - start < LongestQuote && !(IsLineEnd(At(start - 1)) && IsLineEnd(At(start - (At(start - 1) == '\n' && At(start - 2) == '\r' ? 3 : 2)))))
            start--;

        var isInside = false;
        for (; start < Position; start++)
        {
            isInside = At(start) switch
            {
                '“' => true,
                '”' => false,
                '"' => !isInside && !char.IsAsciiDigit(At(start - 1)),
                _ => isInside
            };
        }

        return isInside;
    }

    private static bool IsLineEnd(char value) => value is '\n' or '\r' or '\f';

    private bool Write(string cells)
    {
        Writer.Add(cells);
        Position++;
        return true;
    }

    private bool WritePair(string dots)
    {
        Writer.Add(BrailleWriter.Dots(dots));
        Position += 2;
        return true;
    }
}