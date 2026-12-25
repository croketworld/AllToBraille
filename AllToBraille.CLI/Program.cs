using System.Text;
using AllToBraille.CLI;

Console.OutputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    // The first Ctrl+C lets the current document finish; the second one closes the program.
    e.Cancel = !stop.IsCancellationRequested;
    stop.Cancel();
};
return await new ConsoleApp(Console.In, Console.Out, Console.Error).RunAsync(args, stop.Token).ConfigureAwait(false);