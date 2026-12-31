using AllToBraille.CLI;
using AllToBraille.Core.Conversion;

namespace AllToBraille.Tests;

public sealed class ConsoleAppTests : TestFolder
{
    private readonly List<string> _pages = [];

    private async Task<(int Code, string Output, string Error)> RunAsync(string typed, params string[] arguments)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var app = new ConsoleApp(new StringReader(typed), output, error) { OpenPage = _pages.Add };
        return (await app.RunAsync(arguments), output.ToString(), error.ToString());
    }

    [Fact]
    public async Task ThePagesWithoutTextAreTold()
    {
        var (code, _, error) = await RunAsync("", Pdf("a.pdf", 2, "Hola"));
        Assert.Equal(0, code);
        Assert.Contains("y no están en el resultado: 2", error, StringComparison.Ordinal);

        (_, _, error) = await RunAsync("", Pdf("b.pdf", "Hola"));
        Assert.Empty(error);
    }

    [Fact]
    public void EveryOptionReachesTheConversion()
    {
        var line = CommandLine.Parse(["a.txt", "--output=salida", "-l", "en", "--unicode", "--width", "30", "--lines", "0", "--grade", "1", "--overwrite", "--no-recursive", "--list", "l.json", "--silent", "--log", "r.txt", "--", "-raro.txt"]);
        Assert.Equal(["a.txt", "-raro.txt"], line.Inputs);
        Assert.Equal(["l.json"], line.Lists);
        Assert.Equal((true, "r.txt"), (line.Silent, line.LogPath));
        Assert.Equal(new BrailleConversionOptions { OutputDirectory = "salida", Language = "en", Format = BrailleFormat.Unicode, CellsPerLine = 30, LinesPerPage = 0, Overwrite = true, Recursive = false }, line.Conversion);
    }

    [Theory]
    [InlineData("--nada")]
    [InlineData("--output")]
    [InlineData("--output", "--unicode")]
    [InlineData("--width", "ancho")]
    [InlineData("--unicode=1")]
    [InlineData("--lang", "fr")]
    [InlineData("--silent")]
    [InlineData("a.txt", "--grade", "2")]
    [InlineData("a.txt", "--language", "fr")]
    [InlineData("a.txt", "--width", "5")]
    [InlineData("a.txt", "--lines", "-1")]
    public async Task WrongUseGivesTwoAndSaysWhy(params string[] arguments)
    {
        var (code, output, error) = await RunAsync("", arguments);
        Assert.Equal((2, ""), (code, output));
        Assert.StartsWith("Error: ", error, StringComparison.Ordinal);
        Assert.Contains("--help", error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TheInformationOptionsWork()
    {
        Assert.Contains("OPCIONES", (await RunAsync("", "--help")).Output, StringComparison.Ordinal);
        Assert.Contains(typeof(ConsoleApp).Assembly.GetName().Version!.ToString(3), (await RunAsync("", "--version")).Output, StringComparison.Ordinal);
        Assert.Contains(".docx", (await RunAsync("", "--formats")).Output, StringComparison.OrdinalIgnoreCase);
        await RunAsync("", "--support");
        Assert.Equal([ConsoleApp.SupportUrl], _pages);
        Assert.Contains("OPTIONS", (await RunAsync("", "-h", "--lang", "en")).Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TheResultTheWarningAndTheLogAreShown()
    {
        var (code, output, error) = await RunAsync("", Write("a.txt", "a😀"), "--log", At("log.txt"));
        Assert.Equal(0, code);
        Assert.Contains(At("a.brf"), output, StringComparison.Ordinal);
        Assert.Contains("😀", error, StringComparison.Ordinal);
        await RunAsync("", At("a.txt"), "--log", At("log.txt"));
        Assert.Equal(2, (await File.ReadAllTextAsync(At("log.txt"))).Split("Convertidos: 1").Length - 1);
    }

    [Fact]
    public async Task SilentOnlyShowsErrors()
    {
        Assert.Equal((0, "", ""), await RunAsync("", Write("a.txt"), "--silent"));
        var (code, output, error) = await RunAsync("", At("a.txt"), At("no.txt"), "--silent");
        Assert.Equal((1, ""), (code, output));
        Assert.Contains("no.txt", error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AnEmptyFolderOrAWrongLogIsAnError()
    {
        Directory.CreateDirectory(At("vacía"));
        Assert.Equal(1, (await RunAsync("", At("vacía"))).Code);
        Assert.Equal(1, (await RunAsync("", Write("a.txt"), "--log", Folder)).Code);
        Assert.Equal(1, (await RunAsync("", "--list", At("no.json"))).Code);
    }

    [Fact]
    public async Task TheMenuDoesTheSameAsTheOptions()
    {
        Write("a.txt", "Hello");
        Write("list.json", """["a.txt"]""");
        // English documents, Unicode, no page; a file with an output folder, a list, help, language, support, a mistake and exit.
        var (code, output, _) = await RunAsync($"3\n4\n5\nx\n0\n0\n1\n\"{At("a.txt")}\"\n{At("salida")}\n2\n{At("list.json")}\n\n6\n7\n8\nx\n0\n");
        Assert.Equal(0, code);
        Assert.Equal("⠠⠓⠑⠇⠇⠕", (await File.ReadAllTextAsync(At("salida", "a.unicode.txt"))).Trim());
        Assert.True(File.Exists(At("a.unicode.txt")));
        Assert.Contains("OPCIONES", output, StringComparison.Ordinal);
        Assert.Contains("0. Exit", output, StringComparison.Ordinal);
        Assert.Contains("Choose a number from 0 to 8.", output, StringComparison.Ordinal);
        Assert.Equal([ConsoleApp.SupportUrl], _pages);
        Assert.Equal(0, (await RunAsync("", "--menu")).Code);
    }
}