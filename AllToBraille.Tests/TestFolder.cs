using System.IO.Compression;
using AllToBraille.Core;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

// The language of the texts and the current folder belong to the whole process.
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace AllToBraille.Tests;

/// <summary>A folder with documents that goes away at the end. The texts are in Spanish.</summary>
public abstract class TestFolder : IDisposable
{
    protected TestFolder() => Local.TryUse("es");

    protected string Folder { get; } = Directory.CreateTempSubdirectory("alltobraille-ñ-").FullName;

    public void Dispose()
    {
        Directory.Delete(Folder, recursive: true);
        GC.SuppressFinalize(this);
    }

    protected string At(params string[] parts) => Path.GetFullPath(Path.Combine([Folder, .. parts]));

    protected string Write(string name, string text = "Hola")
    {
        Directory.CreateDirectory(Path.GetDirectoryName(At(name))!);
        File.WriteAllText(At(name), text);
        return At(name);
    }

    protected string Zip(string name, params (string Entry, string Text)[] entries)
    {
        using var zip = ZipFile.Open(At(name), ZipArchiveMode.Create);
        foreach (var (entry, text) in entries)
        {
            using var writer = new StreamWriter(zip.CreateEntry(entry).Open());
            writer.Write(text);
        }

        return At(name);
    }

    protected string Pdf(string name, params string[] lines) => Pdf(name, 0, lines);

    protected string Pdf(string name, int scannedPages, params string[] lines)
    {
        var builder = new PdfDocumentBuilder();
        var font = builder.AddStandard14Font(Standard14Font.Helvetica);
        var page = builder.AddPage(PageSize.A4);
        for (var index = 0; index < lines.Length; index++)
            page.AddText(lines[index], 12, new PdfPoint(50, 750 - (30 * index)), font);
        for (var index = 0; index < scannedPages; index++)
            builder.AddPage(PageSize.A4).AddPng(Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAIAAACQd1PeAAAADElEQVR4nGNgYGAAAAAEAAH2FzhVAAAAAElFTkSuQmCC"), new PdfRectangle(0, 0, 500, 700));
        File.WriteAllBytes(At(name), builder.Build());
        return At(name);
    }
}