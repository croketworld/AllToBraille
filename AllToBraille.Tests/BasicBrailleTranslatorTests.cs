using System.Globalization;
using System.Text;
using AllToBraille.Core.Braille;

namespace AllToBraille.Tests;

public sealed class BasicBrailleTranslatorTests
{
    private static readonly BrailleOptions English = new() { Language = "en-GB" };
    private readonly BasicBrailleTranslator _translator = new();

    [Theory]
    [InlineData("hola", "HOLA")]
    [InlineData("Hola, mañana es 25.", ".HOLA1 MA]ANA ES #BE'")]
    [InlineData("áéíóú", "(!/+)")]
    [InlineData("pingüino", "PING\\INO")]
    [InlineData("¿sí?", "5S/5")]
    [InlineData("ÁRBOL", "..(RBOL")]
    [InlineData("ONCE", "..ONCE")]
    [InlineData("O.N.U.", ".O.N.U")]
    [InlineData("CroketWorld", ".CROKET.WORLD")]
    [InlineData("Siglo XXI", ".SIGLO .XXI")]
    [InlineData("2026", "#BJBF")]
    [InlineData("1,5", "#A1E")]
    [InlineData("1.234,56", "#A'BCD1EF")]
    [InlineData("3b", "#C\"B")]
    [InlineData("3 b", "#C B")]
    [InlineData("3m", "#CM")]
    [InlineData("1.º y 2.ª", "#1O Y #2A")]
    [InlineData("½", "#A2")]
    [InlineData("73.81", "#GC1HA")]
    [InlineData("73’81 y 3.5.", "#GC1HA Y #C1E'")]
    [InlineData("3.5 kg", "#C1E KG")]
    [InlineData("8.2 Prefijo", "#H'B .PREFIJO")]
    [InlineData("a las 18.30 h", "A LAS #AH'CJ H")]
    [InlineData("el 25.12.2026", "EL #BE'AB'BJBF")]
    [InlineData("9°18’27”", "#I0#AH\\#BG\\\\")]
    [InlineData("501\u00A0439\u00A0678", "#EJA'DCI'FGH")]
    [InlineData("10 200 300", "#AJ #BJJ #CJJ")]
    [InlineData("234ae", "#BCD\"A\"E")]
    [InlineData("b1d4", "#\"BA\"DD")]
    [InlineData("mp3", "MP#C")]
    [InlineData("+49 900 000 000", "6#DI#IJJJJJJJJ")]
    [InlineData("Søren Dvořák", ".S,OREN .DVO,R(K")]
    [InlineData("#DíadelaMúsica", "#.D;/ADELA.M;)SICA")]
    [InlineData("cbes2021@once.es", "CBES<+<*\"ONCE'ES")]
    [InlineData("£10 y 4,23€", "\"!#AJ Y #D1BC_E")]
    [InlineData("12:30", "#AB\"1#CJ")]
    [InlineData("20 °C", "#BJ 0.C")]
    [InlineData("x²", "X*#B")]
    [InlineData("5×2", "#E8#B")]
    [InlineData("50 %", "#EJ _0")]
    [InlineData("(sí)", "<S/>")]
    [InlineData("«sí»", "8S/8")]
    [InlineData("ana.perez@croket.tech", "ANA'PEREZ\"CROKET'TECH")]
    [InlineData("a: ana@croket.tech", "A3 9ANA\"CROKET'TECH9")]
    [InlineData("https://croket.tech/a", "CROKET'TECH/A")]
    [InlineData("a😀b", "A B")]
    [InlineData("Ñandú, ÑU", ".]AND)1 ..]U")]
    [InlineData("siglo I a. C.", "SIGLO .I A.C")]
    [InlineData("en 476 d.C., Roma", "EN #DGF D.C1 .ROMA")]
    [InlineData("a las 9 a. m. en casa", "A LAS #I A'M' EN CASA")]
    [InlineData("opción a. Casa", "OPCI+N A' .CASA")]
    [InlineData("una pantalla de 7\"", "UNA PANTALLA DE #G\\\\")]
    [InlineData("dijo \"tengo 7\"", "DIJO 8TENGO #G8")]
    [InlineData("n.º 3, M.ª", "N'O #C1 .M'A")]
    [InlineData("—Sí —dijo—.", "--.S/ --DIJO--'")]
    [InlineData("‘no’", ",8NO,8")]
    public void Spanish(string text, string expected) => Assert.Equal(expected, _translator.TranslateToBrf(text));

    [Theory]
    [InlineData("Hello, World!", ",HELLO1 ,WORLD6")]
    [InlineData("NASA", ",,NASA")]
    [InlineData("McDonald", ",MC,DONALD")]
    [InlineData("THIS IS A LONG TITLE", ",,,THIS IS A LONG TITLE,'")]
    [InlineData("WARNING: KEEP OFF!", ",,,WARNING3 KEEP OFF6,'")]
    [InlineData("(ONE TWO THREE) four", "\"<,,,ONE TWO THREE\">,' FOUR")]
    [InlineData("ONE TWO THREE - four", ",,,ONE TWO THREE,' - FOUR")]
    [InlineData("ONE TWO THREE\nfour", ",,,ONE TWO THREE,'\nFOUR")]
    [InlineData("GO TO ROOM 7B2", ",,,GO TO ROOM #G;B#B,'")]
    [InlineData("4,b", "#D1;B")]
    [InlineData("4.b", "#D4;B")]
    [InlineData("4,k", "#D1K")]
    [InlineData("Æon æon ÆON", ",A,^6EON A^6EON ,,A^6EON")]
    [InlineData("end.", "END4")]
    [InlineData("really?", "REALLY8")]
    [InlineData("\"yes\"", "8YES0")]
    [InlineData("3b", "#C;B")]
    [InlineData("1,234.56", "#A1BCD4EF")]
    [InlineData("12:30", "#AB3#CJ")]
    [InlineData("(a)", "\"<A\">")]
    [InlineData("5%", "#E.0")]
    [InlineData("£10", "@L#AJ")]
    [InlineData("café", "CAF^/E")]
    [InlineData("ana@croket.tech", "ANA@ACROKET4TECH")]
    public void EnglishText(string text, string expected) => Assert.Equal(expected, _translator.TranslateToBrf(text, English));

    [Fact]
    public void LineBreaksAreKept()
    {
        Assert.Equal("⠁\n⠃", _translator.TranslateToUnicode("a\nb"));
        Assert.Equal(3, _translator.TranslateToBrf("a\r\nb\nc").Split('\n').Length);
    }

    [Fact]
    public void DecomposedAccentsAndJoinedLettersAreTheUsualOnes()
    {
        Assert.Equal(_translator.TranslateToUnicode("ñ"), _translator.TranslateToUnicode("n\u0303"));
        Assert.Equal(_translator.TranslateToUnicode("fin"), _translator.TranslateToUnicode("\uFB01n"));
    }

    // Without the ICU library, string.Normalize does nothing: then only the first part is checked.
    [Fact]
    public void TheOwnTableJoinsAccentsLikeUnicode()
    {
        Assert.Equal("ÁÉÍÓÚÜÑáéíóúüñçřệǽ", LatinAccents.Join("A\u0301E\u0301I\u0301O\u0301U\u0301U\u0308N\u0303a\u0301e\u0301i\u0301o\u0301u\u0301u\u0308n\u0303c\u0327r\u030Ce\u0323\u0302æ\u0301"));
        if ("ñ".Normalize(NormalizationForm.FormD).Length == 1)
            return;
        var letters = Enumerable.Range(0xC0, 0x190).Concat(Enumerable.Range(0x1E00, 0x100)).Select(static value => ((char)value).ToString());
        Assert.All(letters, static letter => Assert.Equal(letter.Normalize(), LatinAccents.Join(letter.Normalize(NormalizationForm.FormD))));
    }

    [Theory]
    [InlineData("es-ES")]
    [InlineData("en-US")]
    [InlineData("tr-TR")]
    [InlineData("ar-SA")]
    [InlineData("")]
    public void TheCultureOfTheSystemChangesNothing(string culture)
    {
        // Without the ICU library only the invariant culture exists.
        var wanted = CultureInfo.GetCultures(CultureTypes.AllCultures).FirstOrDefault(item => item.Name == culture) ?? CultureInfo.InvariantCulture;
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = wanted;
        var brf = _translator.TranslateToBrf("Il istanbul, 1.234,56 €, Ñandu. https://i.info/i");
        CultureInfo.CurrentCulture = previous;
        Assert.Equal(".IL ISTANBUL1 #A'BCD1EF _E1 .]ANDU' 9I'INFO/I9", brf);
    }

    [Fact]
    public void ALooseAccentIsNotLostInSilence()
    {
        Assert.Equal(["◌\u0304"], _translator.Translate("x\u0304").InexactCharacters);
        Assert.Empty(_translator.Translate("n\u0303 a\uFE0F").InexactCharacters);
    }

    [Fact]
    public void TheCharactersWithoutASignAreReportedOnce()
    {
        var result = _translator.Translate("a😀b😀");
        Assert.Equal(["😀"], result.InexactCharacters);
        Assert.Empty(_translator.Translate("Hola, ¿qué tal? «Bien»: 3,5 €.").InexactCharacters);
    }

    [Fact]
    public void LinesAndPagesHaveTheSizeAskedFor()
    {
        var text = string.Join(' ', Enumerable.Repeat("Palabra 25 bien-dicho extraordinariamente", 40));
        var brf = _translator.TranslateToBrf(text, new BrailleOptions { CellsPerLine = 20, LinesPerPage = 10 });

        var pages = brf.Split('\f', StringSplitOptions.RemoveEmptyEntries);
        Assert.True(pages.Length > 1);
        Assert.All(pages, static page => Assert.InRange(page.Trim('\r', '\n').Split('\n').Length, 1, 10));
        var lines = brf.Split('\n', '\f').Select(static line => line.TrimEnd('\r')).ToArray();
        Assert.All(lines, static line => Assert.InRange(line.Length, 0, 20));
        Assert.DoesNotContain(lines, static line => line.EndsWith('#') || line.EndsWith('.'));
        Assert.Equal(40, brf.Split("PALABRA").Length - 1);
    }

    [Fact]
    public void AWordLongerThanTheLineIsNotLost()
    {
        var brf = _translator.TranslateToBrf(new string('a', 50), new BrailleOptions { CellsPerLine = 12 });
        Assert.Equal(50, brf.Count(static cell => cell == 'A'));
        Assert.All(brf.Split('\n'), static line => Assert.InRange(line.TrimEnd('\r').Length, 0, 12));
    }

    [Fact]
    public void WrongOptionsAreRejected()
    {
        Assert.Throws<ArgumentException>(() => _translator.Translate("a", new BrailleOptions { Language = "fr" }));
        Assert.Throws<ArgumentException>(() => _translator.Translate("a", new BrailleOptions { Grade = 2 }));
        Assert.Throws<ArgumentException>(() => _translator.Translate("a", new BrailleOptions { CellsPerLine = 5 }));
        Assert.Throws<ArgumentException>(() => _translator.Translate("a", new BrailleOptions { LinesPerPage = -1 }));
    }
}