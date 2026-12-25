using System.Text;
using AllToBraille.Core.Documents;

namespace AllToBraille.Tests;

public sealed class DocumentReaderTests : TestFolder
{
    private readonly DocumentReader _reader = new();

    [Theory]
    [InlineData("a.html", "<html><head><title>x</title><style>p{}</style></head><body><p>Hola</p><p><a href='https://croket.tech'>Adiós</a></p></body></html>")]
    [InlineData("a.xml", "<r><p>Hola</p><p>Adiós</p></r>")]
    [InlineData("a.json", """{ "uno": "Hola", "dos": "Adiós" }""")]
    [InlineData("a.md", "# Hola\n\n**Adiós**")]
    [InlineData("a.csv", "Hola,Adiós\n1,2")]
    [InlineData("a.tsv", "Hola\tAdiós\n1\t2")]
    [InlineData("a.yaml", "uno: Hola\ndos: Adiós")]
    [InlineData("a.rtf", @"{\rtf1\ansi Hola\par Adi\'f3s}")]
    [InlineData("a.txt", "Hola\nAdiós")]
    [InlineData("a.ejemplo", "Hola\nAdiós")]
    public async Task TextFormatsGiveTheirText(string name, string content)
    {
        var text = await _reader.ReadAsync(Write(name, content));
        Assert.Contains("Hola", text, StringComparison.Ordinal);
        Assert.Contains("Adiós", text, StringComparison.Ordinal);
        Assert.DoesNotContain("<", text, StringComparison.Ordinal);
        Assert.DoesNotContain("https", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task WordKeepsTheParagraphsAndDoesNotSplitWords()
    {
        var path = Zip("a.docx",
            ("[Content_Types].xml", """<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/word/document.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"/></Types>"""),
            ("_rels/.rels", """<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="r1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="word/document.xml"/></Relationships>"""),
            ("word/document.xml", """<w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"><w:body><w:p><w:r><w:t>Ho</w:t></w:r><w:r><w:t>la</w:t></w:r></w:p><w:p><w:r><w:t>Adiós</w:t></w:r></w:p></w:body></w:document>"""));
        Assert.Equal(["Hola", "Adiós"], (await _reader.ReadAsync(path)).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
    }

    [Fact]
    public async Task OpenDocumentAndBooksAreRead()
    {
        var odt = Zip("a.odt", ("mimetype", "application/vnd.oasis.opendocument.text"),
            ("content.xml", """<office:document-content xmlns:office="urn:oasis:names:tc:opendocument:xmlns:office:1.0" xmlns:text="urn:oasis:names:tc:opendocument:xmlns:text:1.0"><office:body><office:text><text:p>Hola</text:p><text:p>Adiós</text:p></office:text></office:body></office:document-content>"""));
        var epub = Zip("a.epub", ("mimetype", "application/epub+zip"),
            ("META-INF/container.xml", """<container version="1.0" xmlns="urn:oasis:names:tc:opendocument:xmlns:container"><rootfiles><rootfile full-path="b.opf" media-type="application/oebps-package+xml"/></rootfiles></container>"""),
            ("b.opf", """<package xmlns="http://www.idpf.org/2007/opf" version="3.0"><metadata/><manifest><item id="c2" href="2.xhtml" media-type="application/xhtml+xml"/><item id="c1" href="1.xhtml" media-type="application/xhtml+xml"/></manifest><spine><itemref idref="c1"/><itemref idref="c2"/></spine></package>"""),
            ("1.xhtml", """<html xmlns="http://www.w3.org/1999/xhtml"><body><p>Hola</p></body></html>"""),
            ("2.xhtml", """<html xmlns="http://www.w3.org/1999/xhtml"><body><p>Adiós</p></body></html>"""));
        foreach (var path in new[] { odt, epub })
        {
            var text = await _reader.ReadAsync(path);
            Assert.Equal(["Hola", "Adiós"], text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        }
    }

    // What is inside is many times larger than the file, as usual in long documents.
    [Fact]
    public async Task ACompressedDocumentIsNotTooLarge()
    {
        var paragraphs = string.Concat(Enumerable.Range(0, 5000).Select(static number => $"<text:p>Mañana {number * 7919}</text:p>"));
        var path = Zip("a.odt", ("mimetype", "application/vnd.oasis.opendocument.text"),
            ("content.xml", $"""<office:document-content xmlns:office="urn:oasis:names:tc:opendocument:xmlns:office:1.0" xmlns:text="urn:oasis:names:tc:opendocument:xmlns:text:1.0"><office:body><office:text>{paragraphs}</office:text></office:body></office:document-content>"""));
        Assert.Equal(5000, (await _reader.ReadAsync(path)).Split("Mañana").Length - 1);
    }

    [Fact]
    public async Task PdfGivesItsTextAndAScanExplainsWhatToDo()
    {
        var text = await _reader.ReadAsync(Pdf("a.pdf", "Hola a todos", "Hasta luego"));
        Assert.Contains("Hola a todos", text, StringComparison.Ordinal);
        Assert.Contains("Hasta luego", text, StringComparison.Ordinal);

        var error = await Assert.ThrowsAsync<InvalidDataException>(() => _reader.ReadAsync(Pdf("scan.pdf")));
        Assert.Contains("OCR", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TheUsualEncodingsAreRecognised()
    {
        foreach (var encoding in new[] { new UTF8Encoding(false), new UTF8Encoding(true), Encoding.Unicode, Encoding.BigEndianUnicode, CodePagesEncodingProvider.Instance.GetEncoding(1252)! })
        {
            await File.WriteAllTextAsync(At("a.txt"), "Mañana “sí”", encoding);
            Assert.Equal("Mañana “sí”", await _reader.ReadAsync(At("a.txt")));
        }
    }

    [Theory]
    [InlineData("a.doc", "\0\u0001\0")]
    [InlineData("a.docx", "no es un documento")]
    [InlineData("a.pdf", "no es un documento")]
    [InlineData("a.txt", " \n ")]
    [InlineData("a.brf", "HOLA")]
    [InlineData("a.unicode.txt", "⠓")]
    public async Task WhatCannotBeReadIsAnError(string name, string content) =>
        await Assert.ThrowsAsync<InvalidDataException>(() => _reader.ReadAsync(Write(name, content)));
}