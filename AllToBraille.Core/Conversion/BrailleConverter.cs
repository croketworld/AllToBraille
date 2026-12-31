using System.Diagnostics.CodeAnalysis;
using System.Text;
using AllToBraille.Core.Braille;
using AllToBraille.Core.Documents;

namespace AllToBraille.Core.Conversion;

/// <summary>Converts documents to Braille files.</summary>
/// <param name="translator">Translates the text; by default, <see cref="BasicBrailleTranslator"/>.</param>
public sealed class BrailleConverter(IBrailleTranslator? translator = null)
{
    private readonly IBrailleTranslator _translator = translator ?? new BasicBrailleTranslator();
    private readonly DocumentReader _reader = new();

    /// <summary>Converts the documents of the inputs, one by one. A failure does not stop the others.</summary>
    /// <param name="inputs">Files, folders and lists.</param>
    /// <param name="options">How to convert them.</param>
    /// <param name="progress">Receives each result and how many documents there are.</param>
    /// <param name="cancellationToken">Stops before the next document.</param>
    /// <returns>A result for each document.</returns>
    /// <exception cref="ArgumentException">An option is not valid.</exception>
    public async Task<IReadOnlyList<BrailleConversionResult>> ConvertAsync(IEnumerable<string> inputs, BrailleConversionOptions? options = null, IProgress<(BrailleConversionResult Result, int Total)>? progress = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        options ??= new BrailleConversionOptions();
        var braille = options.Braille;
        braille.Validate();

        var documents = InputList.Expand(inputs, options.Recursive);
        var results = new List<BrailleConversionResult>(documents.Count);
        var written = new HashSet<string>(OperatingSystem.IsLinux() ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase);
        foreach (var document in documents)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var result = await ConvertOneAsync(document, options, braille, written, cancellationToken).ConfigureAwait(false);
            results.Add(result);
            progress?.Report((result, documents.Count));
        }

        return results;
    }

    [SuppressMessage("Design", "CA1031", Justification = "The libraries that read documents can throw anything with a damaged file, and the others must continue.")]
    private async Task<BrailleConversionResult> ConvertOneAsync(string input, BrailleConversionOptions options, BrailleOptions braille, HashSet<string> written, CancellationToken cancellationToken)
    {
        try
        {
            if (!File.Exists(input))
                return Failure(input, Local.T("No existe.", "It does not exist."));
            var document = await _reader.ReadDocumentAsync(input, cancellationToken).ConfigureAwait(false);
            var translation = _translator.Translate(document.Text, braille);
            var output = await SaveAsync(input, translation, options, written, cancellationToken).ConfigureAwait(false);
            return new BrailleConversionResult(input, output, null, translation.InexactCharacters, document.PagesWithoutText);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            return Failure(input, exception.Message);
        }
    }

    private static BrailleConversionResult Failure(string input, string error) => new(input, null, error, []);

    private static async Task<string> SaveAsync(string input, BrailleText translation, BrailleConversionOptions options, HashSet<string> written, CancellationToken cancellationToken)
    {
        var folder = Path.GetFullPath(options.OutputDirectory ?? Path.GetDirectoryName(input)!);
        Directory.CreateDirectory(folder);
        var isBrf = options.Format == BrailleFormat.Brf;
        var (content, encoding) = isBrf
            // Embossers expect the line ends of Windows. ReplaceLineEndings would also remove the page breaks.
            ? (translation.ToBrf().Replace("\r\n", "\n", StringComparison.Ordinal).Replace("\n", "\r\n", StringComparison.Ordinal), Encoding.ASCII)
            : (translation.ToUnicode(), (Encoding)new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

        // It is written apart, so a failure never leaves half a file.
        var temporary = Path.Combine(folder, $".{Guid.NewGuid():N}.tmp");
        try
        {
            await File.WriteAllTextAsync(temporary, content, encoding, cancellationToken).ConfigureAwait(false);
            var name = Path.GetFileNameWithoutExtension(input);
            var suffix = isBrf ? ".brf" : ".unicode.txt";
            for (var number = 0; ; number++)
            {
                var output = Path.Combine(folder, string.Concat(name, number == 0 ? null : $"_{number}", suffix));
                // Two documents with the same name do not replace each other, not even with permission to overwrite.
                if (written.Contains(output) || (!options.Overwrite && File.Exists(output)))
                    continue;
                try
                {
                    File.Move(temporary, output, options.Overwrite);
                    written.Add(output);
                    return output;
                }
                catch (IOException) when (!options.Overwrite && File.Exists(output)) { /* Another program has just taken the name. */ }
            }
        }
        finally
        {
            File.Delete(temporary);
        }
    }
}