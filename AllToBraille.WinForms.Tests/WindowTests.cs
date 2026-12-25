using AllToBraille.Core;
using AllToBraille.Core.Conversion;

namespace AllToBraille.WinForms.Tests;

/// <summary>Uses every control of the window as a person would. It never touches the settings of the user.</summary>
public sealed class WindowTests : IDisposable
{
    // The pictures of the guide need a folder with a short name.
    private readonly string _folder = Environment.GetEnvironmentVariable("ALLTOBRAILLE_TEST_FOLDER") is { Length: > 0 } folder
        ? Directory.CreateDirectory(folder).FullName
        : Directory.CreateTempSubdirectory("alltobraille-window-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string At(string name) => Path.Combine(_folder, name);

    private string Document(string name, string text = "Hola, mañana es 25.")
    {
        Directory.CreateDirectory(Path.GetDirectoryName(At(name))!);
        File.WriteAllText(At(name), text);
        return At(name);
    }

    private WindowDriver Open(string language = "es", Action<MainForm>? prepare = null) => new(() =>
    {
        var settings = WindowSettings.Load(At("window.json"));
        Local.TryUse(settings.InterfaceLanguage ?? language);
        var form = new MainForm(settings, At("window.json"));
        prepare?.Invoke(form);
        return form;
    });

    private static T Control<T>(WindowDriver window, string name) where T : Control => WindowDriver.Find<T>(window.Main, name);

    private static string[] Items(WindowDriver window) => window.Read(() => Control<ListBox>(window, "lstItems").Items.Cast<string>().ToArray());

    private static string Log(WindowDriver window) => window.Read(() => Control<TextBox>(window, "txtLog").Text);

    private static void WaitForResult(WindowDriver window) =>
        window.Until(() => window.Read(() => !Control<Button>(window, "btnCancel").Enabled && Control<TextBox>(window, "txtLog").TextLength > 0), "the result");

    [Fact]
    public void DocumentsAreAddedRemovedAndConverted()
    {
        string uno = Document("uno.txt"), dos = Document("dos.md", "# Ñandú 😀");
        Document("carpeta/tres.txt");
        Directory.CreateDirectory(At("salida"));
        using var window = Open();
        Assert.False(window.Read(() => Control<Button>(window, "btnConvert").Enabled));
        Assert.InRange(window.Read(() => Control<ListBox>(window, "lstItems").PointToScreen(Point.Empty).Y - Control<Button>(window, "btnAddFiles").PointToScreen(Point.Empty).Y), 30, 90);
        window.Picture(window.Main, "vacia-es");

        window.ChooseFiles(window.Main, "btnAddFiles", uno, dos);
        window.ChooseFiles(window.Main, "btnAddFiles", uno);
        window.ChooseFolder(window.Main, "btnAddFolder", At("carpeta"));
        window.Drop(At("no-existe.txt"));
        Assert.Equal(4, Items(window).Length);

        window.Read(() => Control<ListBox>(window, "lstItems").SelectedIndex = 0);
        window.Press(window.Main, "btnRemove");
        window.Read(() => Control<ListBox>(window, "lstItems").SelectedIndex = 0);
        window.Type(window.Main, "lstItems", Keys.Delete);
        Assert.Equal([At("carpeta"), At("no-existe.txt")], Items(window));
        window.Drop(uno, dos);

        window.ChooseFolder(window.Main, "btnBrowse", At("salida"));
        window.Press(window.Main, "btnConvert");
        WaitForResult(window);
        Assert.Contains("Convertidos: 3. Con error: 1.", Log(window), StringComparison.Ordinal);
        Assert.Contains("😀", Log(window), StringComparison.Ordinal);
        Assert.Equal(["dos.brf", "tres.brf", "uno.brf"], Directory.GetFiles(At("salida")).Select(static path => Path.GetFileName(path)).Order(StringComparer.Ordinal));
        window.Picture(window.Main, "resultado-es");
    }

    [Theory]
    [InlineData("es", "ventana-es", "Carta.txt", "Apuntes.md", "Receta.html", "Braille")]
    [InlineData("en", "window-en", "Letter.txt", "Notes.md", "Recipe.html", "Braille")]
    public void SeveralFormatsAreConvertedInBothLanguages(string language, string picture, string text, string markdown, string html, string output)
    {
        string[] documents = [Document(text, "Hola 1"), Document(markdown, "# Hola"), Document(html, "<p>Hola</p>")];
        Directory.CreateDirectory(At(output));
        using var window = Open(language);
        window.Drop(documents);
        window.Read(() => Control<ComboBox>(window, "comboLanguage").SelectedIndex = language == "es" ? 0 : 1);
        window.Write(window.Main, "txtOutput", At(output));
        window.Press(window.Main, "btnConvert");
        WaitForResult(window);
        Assert.Equal(3, Directory.GetFiles(At(output), "*.brf").Length);
        window.Picture(window.Main, picture);
    }

    [Fact]
    public void EverySettingWorksAndIsRemembered()
    {
        var path = Document("nota.txt", "The word 25");
        Document("sub/otra.txt");
        var pages = new List<string>();
        using (var window = Open(prepare: form => form.OpenPage = pages.Add))
        {
            window.Press(window.Main, "btnSupport");
            Assert.Single(pages);
            window.Choose(window.Main, "comboInterfaceLanguage", "English");
            Assert.Equal("&Convert", window.Read(() => Control<Button>(window, "btnConvert").Text));
            window.Choose(window.Main, "comboLanguage", "English");
            window.Read(() => Control<NumericUpDown>(window, "numCells").Value = 5);
            window.Type(window.Main, "numCells", Keys.Tab);
            window.Read(() => Control<TextBox>(window, "txtOutput").Focus());
            window.Until(() => window.Read(() => Control<NumericUpDown>(window, "numCells").Value) == 12, "a line that is wide enough");
            window.Read(() => Control<NumericUpDown>(window, "numLines").Value = 0);
            window.Press(window.Main, "chkRecursive");
            window.Press(window.Main, "chkOverwrite");
            window.Drop(_folder);
            window.Type(window.Main, "txtOutput", Keys.Enter);
            WaitForResult(window);
            Assert.StartsWith(",THE WORD\r\n#BE", File.ReadAllText(At("nota.brf")), StringComparison.Ordinal);
            Assert.False(File.Exists(At(@"sub\otra.brf")));

            window.Choose(window.Main, "comboFormat", "Text with Unicode Braille characters");
            Assert.False(window.Read(() => Control<NumericUpDown>(window, "numCells").Enabled));
            window.Press(window.Main, "btnConvert");
            window.Until(() => File.Exists(At("nota.unicode.txt")), "the Unicode text");
            WaitForResult(window);
            window.Picture(window.Main, "ajustes-en");
            window.Main.BeginInvoke(window.Main.Close);
            window.WaitForExit();
        }

        Assert.Equal(new WindowSettings { InterfaceLanguage = "en", DocumentLanguage = "en", Format = BrailleFormat.Unicode, CellsPerLine = 12, LinesPerPage = 0, Overwrite = true, Recursive = false }, WindowSettings.Load(At("window.json")));
        using var again = Open();
        Assert.Equal(("&Convert", 1, 12m, true, false), again.Read(() => (Control<Button>(again, "btnConvert").Text, Control<ComboBox>(again, "comboFormat").SelectedIndex, Control<NumericUpDown>(again, "numCells").Value, Control<CheckBox>(again, "chkOverwrite").Checked, Control<CheckBox>(again, "chkRecursive").Checked)));
        Assert.True(File.Exists(path));
    }

    [Fact]
    public void ALongConversionCanBeCancelledAndTheWindowCanBeClosed()
    {
        var text = string.Concat(Enumerable.Repeat("Una línea con 25 palabras. ", 20000));
        for (var index = 0; index < 40; index++)
            Document($"muchos/{index:00}.txt", text);
        using var window = Open();
        window.Drop(At("muchos"));
        window.Press(window.Main, "btnConvert");
        window.Until(() => Log(window).Length > 0, "the first result");
        Assert.False(window.Read(() => Control<Button>(window, "btnAddFiles").Enabled));
        window.Press(window.Main, "btnCancel");
        window.Until(() => Log(window).Contains("Cancelado", StringComparison.Ordinal), "the cancellation");
        Assert.InRange(Directory.GetFiles(At("muchos"), "*.brf").Length, 1, 39);

        window.Press(window.Main, "btnConvert");
        window.Until(() => window.Read(() => Control<Button>(window, "btnCancel").Enabled), "the second conversion");
        window.Main.BeginInvoke(window.Main.Close);
        window.WaitForExit();
        Assert.Empty(Directory.GetFiles(At("muchos"), "*.tmp"));
    }

    [Fact]
    public void AnEmptyFolderAndAWrongOutputAreExplained()
    {
        Directory.CreateDirectory(At("vacía"));
        using var window = Open();
        window.Drop(At("vacía"));
        window.Press(window.Main, "btnConvert");
        WaitForResult(window);
        Assert.Contains("No hay documentos", Log(window), StringComparison.Ordinal);

        window.Drop(Document("a.txt"));
        window.Write(window.Main, "txtOutput", Document("archivo"));
        window.Press(window.Main, "btnConvert");
        window.Until(() => Log(window).Contains("Con error: 1.", StringComparison.Ordinal), "the error");
    }

    [Theory]
    [InlineData("{ roto")]
    [InlineData("null")]
    [InlineData("""{ "CellsPerLine": 9999, "DocumentLanguage": "en" }""")]
    public void DamagedSettingsDoNotStopTheWindow(string json)
    {
        File.WriteAllText(At("window.json"), json);
        using var window = Open();
        Assert.True(window.Read(() => window.Main.Visible));
    }
}