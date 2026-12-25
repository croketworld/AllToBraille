using System.Text;
using AllToBraille.Core.Conversion;

namespace AllToBraille.Tests;

public sealed class BrailleConverterTests : TestFolder
{
    private readonly BrailleConverter _converter = new();

    [Fact]
    public async Task EachDocumentIsSavedBesideIt()
    {
        var results = await _converter.ConvertAsync([Write("a.txt", "Hola\nmundo")]);
        Assert.Equal((At("a.brf"), true), (results[0].Output, results[0].Succeeded));
        Assert.Equal(".HOLA\r\nMUNDO", (await File.ReadAllTextAsync(At("a.brf"))).TrimEnd('\r', '\n', '\f'));
        Assert.Equal("Hola\nmundo", await File.ReadAllTextAsync(At("a.txt")));
        Assert.Equal(2, Directory.GetFiles(Folder).Length);
    }

    [Fact]
    public async Task UnicodeHasAByteOrderMarkAndDoesNotFitThePage()
    {
        var results = await _converter.ConvertAsync([Write("a.txt", new string('a', 100))], new BrailleConversionOptions { Format = BrailleFormat.Unicode });
        Assert.Equal(At("a.unicode.txt"), results[0].Output);
        var bytes = await File.ReadAllBytesAsync(At("a.unicode.txt"));
        Assert.Equal(Encoding.UTF8.GetPreamble(), bytes[..3]);
        Assert.Equal(new string('⠁', 100), Encoding.UTF8.GetString(bytes[3..]).TrimEnd('\n', '\r'));
    }

    [Fact]
    public async Task PagesAreSeparated()
    {
        await _converter.ConvertAsync([Write("a.txt", string.Join('\n', Enumerable.Repeat("a", 30)))]);
        var brf = await File.ReadAllTextAsync(At("a.brf"));
        Assert.Equal(25, brf.Split('\f')[0].Count(static cell => cell == 'A'));
        Assert.Equal(5, brf.Split('\f')[1].Count(static cell => cell == 'A'));
    }

    [Fact]
    public async Task NothingIsReplacedWithoutPermission()
    {
        Write("a.brf", "mío");
        var results = await _converter.ConvertAsync([Write("a.txt")]);
        Assert.Equal(At("a_1.brf"), results[0].Output);
        Assert.Equal("mío", await File.ReadAllTextAsync(At("a.brf")));

        results = await _converter.ConvertAsync([At("a.txt")], new BrailleConversionOptions { Overwrite = true });
        Assert.Equal(At("a.brf"), results[0].Output);
        Assert.StartsWith(".HOLA", await File.ReadAllTextAsync(At("a.brf")), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DocumentsWithTheSameNameDoNotReplaceEachOther(bool overwrite)
    {
        var options = new BrailleConversionOptions { OutputDirectory = At("salida", "nueva"), Overwrite = overwrite };
        var results = await _converter.ConvertAsync([Write("uno/a.txt", "uno"), Write("dos/a.txt", "dos"), Write("dos/a.md", "tres")], options);
        Assert.Equal(["a.brf", "a_1.brf", "a_2.brf"], results.Select(static result => Path.GetFileName(result.Output)!));
        Assert.StartsWith("DOS", await File.ReadAllTextAsync(results[1].Output!), StringComparison.Ordinal);
    }

    [Fact]
    public async Task AFailureDoesNotStopTheOthers()
    {
        var results = await _converter.ConvertAsync([At("no.txt"), Write("roto.docx", "x"), Write("b.txt", "a😀")]);
        Assert.Equal([false, false, true], results.Select(static result => result.Succeeded));
        Assert.Equal("No existe.", results[0].Error);
        Assert.Equal(["😀"], results[2].InexactCharacters);
        Assert.Equal(3, Directory.GetFiles(Folder).Length);
    }

    [Fact]
    public async Task AnOutputThatCannotBeUsedIsAnError()
    {
        var results = await _converter.ConvertAsync([Write("a.txt")], new BrailleConversionOptions { OutputDirectory = Write("archivo") });
        Assert.False(results[0].Succeeded);
    }

    [Fact]
    public async Task CancellingKeepsWhatIsDone()
    {
        using var stop = new CancellationTokenSource();
        var progress = new Notice(stop.Cancel);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _converter.ConvertAsync([Write("a.txt"), Write("b.txt")], progress: progress, cancellationToken: stop.Token));
        Assert.True(File.Exists(At("a.brf")));
        Assert.False(File.Exists(At("b.brf")));
    }

    [Fact]
    public async Task WrongOptionsAreRejectedBeforeWriting()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _converter.ConvertAsync([Write("a.txt")], new BrailleConversionOptions { Grade = 2 }));
        await Assert.ThrowsAsync<ArgumentException>(() => _converter.ConvertAsync([At("a.txt")], new BrailleConversionOptions { CellsPerLine = 3 }));
        Assert.Single(Directory.GetFiles(Folder));
    }

    private sealed class Notice(Action action) : IProgress<(BrailleConversionResult Result, int Total)>
    {
        public void Report((BrailleConversionResult Result, int Total) value) => action();
    }
}