using System.Text;
using MarkupToPlain.Core.Conversion;
using MarkupToPlain.Core.Diagnostics;
using MarkupToPlain.Core.Formats;
using MarkupToPlain.Formats;

namespace AllToBraille.Core.Documents;

/// <summary>Reads the text of a document in any of the supported formats.</summary>
public sealed class DocumentReader
{
    // It also counts what is inside a compressed document, which is much larger than its file.
    private const long SmallestLimit = 256L * 1024 * 1024;

    // The name that MarkupToPlain gives to this loss.
    private const string PagesWithoutTextFeature = "ScannedOrNonSelectablePdf";

    private static readonly FormatIdentifier PlainText = new("txt");
    private static readonly FormatRegistry Registry = FormatCatalog.CreateDefaultRegistry();
    private static readonly Encoding Strict = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
    private static readonly Encoding Western = CodePagesEncodingProvider.Instance.GetEncoding(1252)!;

    private readonly DocumentConversionEngine _engine = FormatCatalog.CreateDefaultEngine();

    /// <summary>Gets the extensions that a folder is searched for, with their dot and in order.</summary>
    public static IReadOnlyList<string> Extensions { get; } =
        [.. Registry.GetDescriptors().Where(static format => Registry.GetReader(format.Id) is not null)
            .SelectMany(static format => format.Extensions)
            .Select(static extension => "." + extension.TrimStart('.'))
            .Append(".txt").Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.Ordinal)];

    /// <summary>Tells whether a file has one of the supported extensions and is not a result of this program.</summary>
    /// <param name="path">The path of the file.</param>
    /// <returns><see langword="true"/> if it can be converted.</returns>
    public static bool IsSupported(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return !IsBraille(path) && Extensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>Reads the text of a document.</summary>
    /// <param name="path">The path of the document.</param>
    /// <param name="cancellationToken">Cancels the reading.</param>
    /// <returns>The text, never empty.</returns>
    /// <exception cref="InvalidDataException">The document is damaged, is not text or has no text.</exception>
    public async Task<string> ReadAsync(string path, CancellationToken cancellationToken = default) =>
        (await ReadDocumentAsync(path, cancellationToken).ConfigureAwait(false)).Text;

    /// <summary>Reads the text of a document and tells how many of its pages are only an image.</summary>
    /// <param name="path">The path of the document.</param>
    /// <param name="cancellationToken">Cancels the reading.</param>
    /// <returns>The text and the pages that are only an image.</returns>
    /// <exception cref="InvalidDataException">The document is damaged, is not text or has no text.</exception>
    public async Task<DocumentText> ReadDocumentAsync(string path, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (IsBraille(path))
            throw new InvalidDataException(Local.T("Ya está en braille.", "It is already in Braille."));

        var bytes = await File.ReadAllBytesAsync(path, cancellationToken).ConfigureAwait(false);
        var extension = Path.GetExtension(path);
        var (text, pagesWithoutText) = Registry.FindByExtension(extension).Any(static format => Registry.GetReader(format.Id) is not null)
            ? await ConvertAsync(path, bytes, cancellationToken).ConfigureAwait(false)
            : (ReadPlainText(bytes), 0);
        return string.IsNullOrWhiteSpace(text)
            ? throw new InvalidDataException(extension.Equals(".pdf", StringComparison.OrdinalIgnoreCase)
                ? Local.T("No tiene texto que se pueda seleccionar. Si es un documento escaneado, pásalo antes por un programa de reconocimiento de texto (OCR).", "It has no text that can be selected. If it is a scanned document, use a text recognition (OCR) program first.")
                : Local.T("No tiene texto.", "It has no text."))
            : new DocumentText(text, pagesWithoutText);
    }

    private static bool IsBraille(string path) =>
        path.EndsWith(".brf", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".unicode.txt", StringComparison.OrdinalIgnoreCase);

    private async Task<(string? Text, int PagesWithoutText)> ConvertAsync(string path, byte[] bytes, CancellationToken cancellationToken)
    {
        using var stream = new MemoryStream(bytes, writable: false);
        using var input = new FormatInput(stream, Path.GetFileName(path));
        // The address of a link would interrupt the reading.
        var options = new ConversionOptions { IncludeLinkTargets = false, DefaultEncoding = Guess(bytes), MaxInputBytes = Math.Max(SmallestLimit, bytes.LongLength) };
        var result = await _engine.ConvertAsync(input, PlainText, options, cancellationToken: cancellationToken).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        if (result.Succeeded)
            return (result.Content, result.LossReport.Items.Where(static item => item.Feature == PagesWithoutTextFeature).Sum(static item => item.Occurrences));
        var reason = result.Diagnostics.Where(static item => item.Severity >= DiagnosticSeverity.Error).Select(static item => item.Message).FirstOrDefault();
        throw new InvalidDataException(string.Concat(Local.T("No se puede leer; puede estar dañado.", "It cannot be read; it may be damaged."), reason is null ? null : " " + reason));
    }

    private static string ReadPlainText(byte[] bytes)
    {
        var text = Decode(bytes);
        return text.Contains('\0', StringComparison.Ordinal)
            ? throw new InvalidDataException(Local.T("Este formato no se admite.", "This format is not supported."))
            : text;
    }

    /// <summary>Reads a text by its byte order mark or, without one, as UTF-8 or Windows-1252.</summary>
    internal static string Decode(byte[] bytes)
    {
        using var reader = new StreamReader(new MemoryStream(bytes, writable: false), Guess(bytes), detectEncodingFromByteOrderMarks: true);
        return reader.ReadToEnd();
    }

    private static Encoding Guess(byte[] bytes)
    {
        // DOCX, EPUB and the like are ZIP files with UTF-8 texts inside.
        if (bytes.AsSpan().StartsWith("PK"u8))
            return Encoding.UTF8;
        try
        {
            _ = Strict.GetCharCount(bytes);
            return Encoding.UTF8;
        }
        catch (DecoderFallbackException)
        {
            return Western;
        }
    }
}