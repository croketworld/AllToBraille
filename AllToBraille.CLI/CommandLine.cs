using System.Globalization;
using AllToBraille.Core;
using AllToBraille.Core.Conversion;

namespace AllToBraille.CLI;

#pragma warning disable CA1307 // StartsWith(char) is always ordinal.

internal enum Command { Convert, Menu, Help, Version, Support, Formats }

/// <summary>What the user asked for in the command line.</summary>
internal sealed record CommandLine
{
    public Command Command { get; init; }
    public IReadOnlyList<string> Inputs { get; init; } = [];
    public IReadOnlyList<string> Lists { get; init; } = [];
    public BrailleConversionOptions Conversion { get; init; } = new();
    public bool Silent { get; init; }
    public string? LogPath { get; init; }

    /// <summary>Reads the arguments. The language of the texts changes at once, so the errors also use it.</summary>
    /// <exception cref="ArgumentException">An argument is not valid.</exception>
    public static CommandLine Parse(IReadOnlyList<string> arguments)
    {
        UseLanguage(arguments);
        var inputs = new List<string>();
        var lists = new List<string>();
        var line = new CommandLine();
        var onlyPaths = false;
        for (var index = 0; index < arguments.Count; index++)
        {
            var argument = arguments[index];
            if (onlyPaths || !argument.StartsWith('-') || argument == "-")
            {
                inputs.Add(argument);
                continue;
            }

            var separator = argument.StartsWith("--", StringComparison.Ordinal) ? argument.IndexOf('=', StringComparison.Ordinal) : -1;
            var name = separator < 0 ? argument : argument[..separator];
            var isValueUsed = false;
            string Value()
            {
                isValueUsed = true;
                if (separator >= 0)
                    return argument[(separator + 1)..];
                // A value cannot be another option, but it can be a negative number.
                return index + 1 < arguments.Count && (!arguments[index + 1].StartsWith('-') || int.TryParse(arguments[index + 1], CultureInfo.InvariantCulture, out _))
                    ? arguments[++index]
                    : throw new ArgumentException(Local.T($"Falta el valor de {name}.", $"The value of {name} is missing."));
            }

            int Number()
            {
                var text = Value();
                return int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number)
                    ? number
                    : throw new ArgumentException(Local.T($"{name} necesita un número entero, no «{text}».", $"{name} needs a whole number, not '{text}'."));
            }

            var conversion = line.Conversion;
            switch (name)
            {
                case "--": onlyPaths = true; break;
                case "-h" or "--help": line = line with { Command = Command.Help }; break;
                case "--version": line = line with { Command = Command.Version }; break;
                case "--menu": line = line with { Command = Command.Menu }; break;
                case "--support": line = line with { Command = Command.Support }; break;
                case "--formats": line = line with { Command = Command.Formats }; break;
                case "--lang": _ = Value(); break;
                case "-o" or "--output": line = line with { Conversion = conversion with { OutputDirectory = Value() } }; break;
                case "-l" or "--language": line = line with { Conversion = conversion with { Language = Value() } }; break;
                case "--grade": line = line with { Conversion = conversion with { Grade = Number() } }; break;
                case "--width": line = line with { Conversion = conversion with { CellsPerLine = Number() } }; break;
                case "--lines": line = line with { Conversion = conversion with { LinesPerPage = Number() } }; break;
                case "-u" or "--unicode": line = line with { Conversion = conversion with { Format = BrailleFormat.Unicode } }; break;
                case "--overwrite": line = line with { Conversion = conversion with { Overwrite = true } }; break;
                case "--no-recursive": line = line with { Conversion = conversion with { Recursive = false } }; break;
                case "--list": lists.Add(Value()); break;
                case "--silent": line = line with { Silent = true }; break;
                case "--log": line = line with { LogPath = Value() }; break;
                default: throw new ArgumentException(Local.T($"No existe la opción {name}.", $"There is no option {name}."));
            }

            if (separator >= 0 && !isValueUsed)
                throw new ArgumentException(Local.T($"{name} no lleva valor.", $"{name} does not take a value."));
        }

        return line with { Inputs = inputs, Lists = lists };
    }

    private static void UseLanguage(IReadOnlyList<string> arguments)
    {
        for (var index = 0; index < arguments.Count && arguments[index] != "--"; index++)
        {
            var language = arguments[index].StartsWith("--lang=", StringComparison.Ordinal) ? arguments[index][7..]
                : arguments[index] == "--lang" && index + 1 < arguments.Count ? arguments[index + 1]
                : null;
            if (language is not null && !Local.TryUse(language))
                throw new ArgumentException(Local.T($"No hay textos en «{language}». Usa es o en.", $"There are no texts in '{language}'. Use es or en."));
        }
    }
}