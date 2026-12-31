using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using AllToBraille.Core;
using AllToBraille.Core.Braille;
using AllToBraille.Core.Conversion;
using AllToBraille.Core.Documents;

namespace AllToBraille.CLI;

/// <summary>The console program: it only reads what the user asks for and shows the results.</summary>
internal sealed class ConsoleApp(TextReader input, TextWriter output, TextWriter error)
{
    public const string SupportUrl = "https://github.com/croketworld/AllToBraille/issues/new";
    private const int Success = 0, SomeFailed = 1, WrongUse = 2;

    /// <summary>Opens a web page. The tests change it.</summary>
    public Action<string> OpenPage { get; init; } = static address => Process.Start(new ProcessStartInfo(address) { UseShellExecute = true })?.Dispose();

    private static string Version => typeof(ConsoleApp).Assembly.GetName().Version!.ToString(3);

    public static string Help => Local.T(
        $"""
        AllToBraille {Version} — CroketWorld
        Convierte documentos a braille en español y en inglés.

        USO
          alltobraille [opciones] <archivo|carpeta|lista> [...]
          alltobraille carta.docx
          alltobraille apuntes --output braille
          alltobraille --language en --unicode letter.txt

        Sin argumentos se abre el menú.

        OPCIONES
          -o, --output <carpeta>    Dónde guardar; si no la indicas, junto a cada documento.
          -l, --language <es|en>    Idioma de los documentos (predeterminado: es).
          -u, --unicode             Crea texto con caracteres braille Unicode en lugar de .brf.
              --width <celdas>      Celdas de una línea en .brf (predeterminado: {BrailleOptions.DefaultCellsPerLine}); 0, sin ajustar.
              --lines <líneas>      Líneas de una página en .brf (predeterminado: {BrailleOptions.DefaultLinesPerPage}); 0, sin páginas.
              --grade <1>           Grado del braille; solo hay 1, sin contracciones.
              --list <archivo>      Convierte los documentos de una lista .json o .txt.
              --no-recursive        No entra en las subcarpetas.
              --overwrite           Reemplaza los archivos que ya existen; si no, el nuevo recibe un número.
              --silent              Solo muestra los errores.
              --log <archivo>       Añade a un archivo los resultados y los errores.
              --formats             Muestra los formatos que puede leer.
              --lang <es|en>        Idioma del programa.
              --menu                Abre el menú.
              --support             Abre la página para informar de un problema.
              --version, -h, --help
              --                    El resto de argumentos son rutas.

        Una traducción automática puede tener errores: pide a una persona usuaria de
        braille que revise el resultado antes de imprimirlo o publicarlo.
        """,
        $"""
        AllToBraille {Version} — CroketWorld
        Converts documents to Spanish and English Braille.

        USAGE
          alltobraille [options] <file|folder|list> [...]
          alltobraille --language en letter.docx
          alltobraille --language en notes --output braille
          alltobraille --language en --unicode letter.txt

        Without arguments, the menu opens.

        OPTIONS
          -o, --output <folder>     Where to save; if you leave it out, beside each document.
          -l, --language <es|en>    Language of the documents (default: es, Spanish).
          -u, --unicode             Creates text with Unicode Braille characters instead of .brf.
              --width <cells>       Cells in a .brf line (default: {BrailleOptions.DefaultCellsPerLine}); 0 does not fit it.
              --lines <lines>       Lines in a .brf page (default: {BrailleOptions.DefaultLinesPerPage}); 0 does not use pages.
              --grade <1>           Braille grade; there is only 1, uncontracted.
              --list <file>         Converts the documents of a .json or .txt list.
              --no-recursive        Does not go into subfolders.
              --overwrite           Replaces existing files; otherwise the new one gets a number.
              --silent              Only shows errors.
              --log <file>          Adds the results and the errors to a file.
              --formats             Shows the formats that it can read.
              --lang <es|en>        Language of the program.
              --menu                Opens the menu.
              --support             Opens the page to report a problem.
              --version, -h, --help
              --                    The other arguments are paths.

        An automatic translation can have mistakes: ask a Braille reader to check the
        result before embossing or publishing it.
        """);

    public async Task<int> RunAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken = default)
    {
        CommandLine line;
        try
        {
            line = CommandLine.Parse(arguments);
        }
        catch (ArgumentException exception)
        {
            return await RejectAsync(exception.Message).ConfigureAwait(false);
        }

        switch (line.Command)
        {
            case Command.Help:
                await SayAsync(Help).ConfigureAwait(false);
                return Success;
            case Command.Version:
                await SayAsync($"AllToBraille {Version}").ConfigureAwait(false);
                return Success;
            case Command.Formats:
                await SayAsync(string.Join(' ', DocumentReader.Extensions)).ConfigureAwait(false);
                return Success;
            case Command.Support:
                await ShowSupportAsync().ConfigureAwait(false);
                return Success;
            case Command.Menu:
                return await RunMenuAsync(line.Conversion, cancellationToken).ConfigureAwait(false);
            case Command.Convert when line.Inputs.Count + line.Lists.Count == 0:
                return line.Silent
                    ? await RejectAsync(Local.T("Falta indicar un archivo, una carpeta o una lista.", "A file, a folder or a list is missing.")).ConfigureAwait(false)
                    : await RunMenuAsync(line.Conversion, cancellationToken).ConfigureAwait(false);
            default:
                return await ConvertAsync(line, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task<int> ConvertAsync(CommandLine line, CancellationToken cancellationToken)
    {
        var log = new StringBuilder();
        try
        {
            var inputs = line.Inputs.Concat(line.Lists.SelectMany(InputList.Read)).ToArray();
            var progress = new Reporter(result => Show(result, line.Silent, log));
            var results = await new BrailleConverter().ConvertAsync(inputs, line.Conversion, progress, cancellationToken).ConfigureAwait(false);
            if (results.Count == 0)
            {
                Tell(error, Local.T("No hay documentos que convertir ahí.", "There are no documents to convert there."), log);
                return Finish(line.LogPath, log, SomeFailed);
            }

            var failed = results.Count(static result => !result.Succeeded);
            if (!line.Silent)
                Tell(output, Local.T($"Convertidos: {results.Count - failed}. Con error: {failed}.", $"Converted: {results.Count - failed}. With errors: {failed}."), log);
            return Finish(line.LogPath, log, failed == 0 ? Success : SomeFailed);
        }
        catch (ArgumentException exception)
        {
            return await RejectAsync(exception.Message).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            Tell(error, Local.T("Cancelado. Lo ya convertido se conserva.", "Cancelled. What was already converted is kept."), log);
            return Finish(line.LogPath, log, SomeFailed);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            Tell(error, "Error: " + exception.Message, log);
            return Finish(line.LogPath, log, SomeFailed);
        }
    }

    private void Show(BrailleConversionResult result, bool silent, StringBuilder log)
    {
        if (!result.Succeeded)
        {
            Tell(error, $"Error: {result.Input}: {result.Error}", log);
            return;
        }

        if (!silent)
            Tell(output, $"{result.Input} → {result.Output}", log);
        // What is lost is as important as an error.
        if (result.PagesWithoutText > 0)
            Tell(error, Local.T("  Aviso: páginas que son solo imagen (escaneadas) y no están en el resultado: ", "  Warning: pages that are only an image (scanned) and are not in the result: ") + result.PagesWithoutText.ToString(CultureInfo.InvariantCulture), log);
        if (result.InexactCharacters.Count > 0)
            Tell(error, Local.T("  Aviso: sin signo propio en braille: ", "  Warning: without a Braille sign of their own: ") + string.Join(' ', result.InexactCharacters), log);
    }

    private static void Tell(TextWriter writer, string text, StringBuilder log)
    {
        writer.WriteLine(text);
        log.AppendLine(text);
    }

    private int Finish(string? path, StringBuilder log, int code)
    {
        if (path is null)
            return code;
        try
        {
            File.AppendAllText(path, string.Create(CultureInfo.InvariantCulture, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}]{Environment.NewLine}{log}"));
            return code;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            error.WriteLine(Local.T("No se puede escribir el registro: ", "The log cannot be written: ") + exception.Message);
            return SomeFailed;
        }
    }

    private Task SayAsync(string text) => output.WriteLineAsync(text);

    private async Task<int> RejectAsync(string message)
    {
        await error.WriteLineAsync("Error: " + message).ConfigureAwait(false);
        await error.WriteLineAsync(Local.T("Escribe alltobraille --help para ver las opciones.", "Type alltobraille --help to see the options.")).ConfigureAwait(false);
        return WrongUse;
    }

    private async Task ShowSupportAsync()
    {
        await SayAsync(SupportUrl).ConfigureAwait(false);
        try
        {
            OpenPage(SupportUrl);
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException or PlatformNotSupportedException)
        {
            // The address is already on the screen.
        }
    }

    private async Task<int> RunMenuAsync(BrailleConversionOptions conversion, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            await SayAsync(Local.T(
                $"""

                AllToBraille {Version}
                  1. Convertir archivos o una carpeta
                  2. Convertir una lista
                  3. Idioma de los documentos: {(conversion.Language.StartsWith("en", StringComparison.OrdinalIgnoreCase) ? "inglés" : "español")}
                  4. Archivo que se crea: {(conversion.Format == BrailleFormat.Brf ? ".brf" : "texto braille Unicode")}
                  5. Página: {Describe(conversion)}
                  6. Ayuda
                  7. English
                  8. Informar de un problema
                  0. Salir
                """,
                $"""

                AllToBraille {Version}
                  1. Convert files or a folder
                  2. Convert a list
                  3. Language of the documents: {(conversion.Language.StartsWith("en", StringComparison.OrdinalIgnoreCase) ? "English" : "Spanish")}
                  4. File to create: {(conversion.Format == BrailleFormat.Brf ? ".brf" : "Unicode Braille text")}
                  5. Page: {Describe(conversion)}
                  6. Help
                  7. Español
                  8. Report a problem
                  0. Exit
                """)).ConfigureAwait(false);
            var option = await AskAsync(Local.T("Opción: ", "Option: ")).ConfigureAwait(false);
            switch (option)
            {
                case null or "0":
                    return Success;
                case "1":
                    if (await AskAsync(Local.T("Ruta del archivo o de la carpeta: ", "Path of the file or folder: ")).ConfigureAwait(false) is { Length: > 0 } path)
                        await ConvertAsync(new CommandLine { Inputs = [path], Conversion = await AskOutputAsync(conversion).ConfigureAwait(false) }, cancellationToken).ConfigureAwait(false);
                    break;
                case "2":
                    if (await AskAsync(Local.T("Ruta de la lista (.json o .txt): ", "Path of the list (.json or .txt): ")).ConfigureAwait(false) is { Length: > 0 } list)
                        await ConvertAsync(new CommandLine { Lists = [list], Conversion = await AskOutputAsync(conversion).ConfigureAwait(false) }, cancellationToken).ConfigureAwait(false);
                    break;
                case "3":
                    conversion = conversion with { Language = conversion.Language.StartsWith("en", StringComparison.OrdinalIgnoreCase) ? "es" : "en" };
                    break;
                case "4":
                    conversion = conversion with { Format = conversion.Format == BrailleFormat.Brf ? BrailleFormat.Unicode : BrailleFormat.Brf };
                    break;
                case "5":
                    conversion = conversion with
                    {
                        CellsPerLine = await AskNumberAsync(Local.T("Celdas de una línea (0, sin ajustar)", "Cells in a line (0 does not fit it)"), conversion.CellsPerLine, BrailleOptions.MinimumCellsPerLine).ConfigureAwait(false),
                        LinesPerPage = await AskNumberAsync(Local.T("Líneas de una página (0, sin páginas)", "Lines in a page (0 does not use pages)"), conversion.LinesPerPage, 1).ConfigureAwait(false)
                    };
                    break;
                case "6":
                    await SayAsync(Help).ConfigureAwait(false);
                    break;
                case "7":
                    Local.TryUse(Local.IsSpanish ? "en" : "es");
                    break;
                case "8":
                    await ShowSupportAsync().ConfigureAwait(false);
                    break;
                default:
                    await SayAsync(Local.T("Elige un número del 0 al 8.", "Choose a number from 0 to 8.")).ConfigureAwait(false);
                    break;
            }
        }

        return SomeFailed;
    }

    private static string Describe(BrailleConversionOptions conversion) =>
        string.Concat(
            conversion.CellsPerLine == 0 ? Local.T("sin ajustar las líneas", "lines not fitted") : Local.T($"{conversion.CellsPerLine} celdas", $"{conversion.CellsPerLine} cells"),
            ", ",
            conversion.LinesPerPage == 0 ? Local.T("sin páginas", "no pages") : Local.T($"{conversion.LinesPerPage} líneas", $"{conversion.LinesPerPage} lines"));

    // The console adds quotes when a file is dragged to it.
    private async Task<string?> AskAsync(string question)
    {
        await output.WriteAsync(question).ConfigureAwait(false);
        return (await input.ReadLineAsync().ConfigureAwait(false))?.TrimStart('\uFEFF').Trim().Trim('"');
    }

    private async Task<BrailleConversionOptions> AskOutputAsync(BrailleConversionOptions conversion)
    {
        var folder = await AskAsync(Local.T("Carpeta para guardar (Intro, junto al original): ", "Folder to save to (Enter, beside the original): ")).ConfigureAwait(false);
        return string.IsNullOrEmpty(folder) ? conversion : conversion with { OutputDirectory = folder };
    }

    private async Task<int> AskNumberAsync(string question, int current, int minimum)
    {
        while (true)
        {
            var answer = await AskAsync($"{question} [{current}]: ").ConfigureAwait(false);
            if (string.IsNullOrEmpty(answer))
                return current;
            if (int.TryParse(answer, NumberStyles.None, CultureInfo.InvariantCulture, out var number) && (number == 0 || number >= minimum))
                return number;
            await SayAsync(Local.T($"Escribe 0 o un número desde {minimum}.", $"Type 0 or a number from {minimum}.")).ConfigureAwait(false);
        }
    }

    /// <summary>Shows each result at once and in order, unlike <see cref="Progress{T}"/>.</summary>
    private sealed class Reporter(Action<BrailleConversionResult> show) : IProgress<(BrailleConversionResult Result, int Total)>
    {
        public void Report((BrailleConversionResult Result, int Total) value) => show(value.Result);
    }
}