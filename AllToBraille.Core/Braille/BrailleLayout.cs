using System.Text;

namespace AllToBraille.Core.Braille;

/// <summary>Writes a translation, fitting it to the width and height of a Braille page if asked to.</summary>
internal sealed class BrailleLayout
{
    private const string NewLine = "\r\n";
    private const char FormFeed = '\f';
    private const int Hyphen = 0b100100;

    private readonly StringBuilder _output = new();
    private readonly StringBuilder _line = new();
    private readonly Func<int, char> _toCell;
    private readonly int _width;
    private readonly int _height;
    private int _linesInPage;

    private BrailleLayout(BrailleOptions options, Func<int, char> toCell)
    {
        _width = options.CellsPerLine == 0 ? int.MaxValue : options.CellsPerLine;
        _height = options.LinesPerPage == 0 ? int.MaxValue : options.LinesPerPage;
        _toCell = toCell;
    }

    internal static string Write(IReadOnlyList<BrailleUnit> units, BrailleOptions options, Func<int, char> toCell)
    {
        if (options.CellsPerLine == 0 && options.LinesPerPage == 0)
            return WriteAsIs(units, toCell);

        var layout = new BrailleLayout(options, toCell);
        layout.Fit(units);
        return layout._output.ToString();
    }

    private static string WriteAsIs(IReadOnlyList<BrailleUnit> units, Func<int, char> toCell)
    {
        var output = new StringBuilder(units.Count);
        foreach (var unit in units)
        {
            if (unit.Kind == BrailleUnitKind.LineBreak)
                output.Append(unit.Cells);
            else if (unit.Kind == BrailleUnitKind.PageBreak)
                output.Append(FormFeed);
            else
                foreach (var cell in unit.Cells)
                    output.Append(toCell(cell));
        }

        return output.ToString();
    }

    private void Fit(IReadOnlyList<BrailleUnit> units)
    {
        var word = new List<BrailleUnit>();
        var spaces = 0;
        var lineIsOpen = false;

        foreach (var unit in units)
        {
            if (unit.Kind is BrailleUnitKind.Cells or BrailleUnitKind.AddressCells or BrailleUnitKind.BreakOpportunity)
            {
                word.Add(unit);
                continue;
            }

            PlaceWord(word, ref spaces);
            switch (unit.Kind)
            {
                case BrailleUnitKind.Space:
                    spaces++;
                    lineIsOpen = true;
                    continue;
                case BrailleUnitKind.LineBreak:
                    EndLine();
                    break;
                default:
                    if (_line.Length > 0)
                        EndLine();
                    EndPage();
                    break;
            }

            spaces = 0;
            lineIsOpen = false;
        }

        PlaceWord(word, ref spaces);
        if (lineIsOpen || _line.Length > 0)
            WriteLine();
    }

    private void PlaceWord(List<BrailleUnit> word, ref int spaces)
    {
        if (word.Count == 0)
            return;

        // Leading spaces are kept as indentation, unless they would fill the line.
        if (_line.Length == 0 && spaces >= _width / 2)
            spaces = 0;

        var length = word.Sum(static unit => unit.Cells.Length);
        if (_line.Length + spaces + length <= _width)
        {
            AppendBlanks(spaces);
            word.ForEach(Append);
        }
        else
        {
            PlaceInParts(SplitAtBreaks(word), spaces);
        }

        word.Clear();
        spaces = 0;
    }

    private void PlaceInParts(List<List<BrailleUnit>> parts, int spaces)
    {
        foreach (var part in parts)
        {
            var length = part.Sum(static unit => unit.Cells.Length);
            if (_line.Length + spaces + length <= _width)
            {
                AppendBlanks(spaces);
                part.ForEach(Append);
            }
            else
            {
                if (_line.Length > 0)
                    EndLine();
                PlaceLongPart(part);
            }

            spaces = 0;
        }
    }

    // Only a piece longer than a whole line is divided inside.
    private void PlaceLongPart(List<BrailleUnit> part)
    {
        for (var i = 0; i < part.Count; i++)
        {
            var isAddress = part[i].Kind == BrailleUnitKind.AddressCells;
            var room = _width - _line.Length;
            var isLast = i == part.Count - 1;
            if (part[i].Cells.Length > (isLast || isAddress ? room : room - 1))
            {
                if (!isAddress)
                    _line.Append(_toCell(Hyphen));
                EndLine();
            }

            Append(part[i]);
        }
    }

    private static List<List<BrailleUnit>> SplitAtBreaks(List<BrailleUnit> word)
    {
        List<List<BrailleUnit>> parts = [[]];
        foreach (var unit in word)
        {
            if (unit.Kind != BrailleUnitKind.BreakOpportunity)
                parts[^1].Add(unit);
            else if (parts[^1].Count > 0)
                parts.Add([]);
        }

        if (parts[^1].Count == 0)
            parts.RemoveAt(parts.Count - 1);
        return parts;
    }

    private void Append(BrailleUnit unit)
    {
        foreach (var cell in unit.Cells)
            _line.Append(_toCell(cell));
    }

    private void AppendBlanks(int count) => _line.Append(_toCell(0), count);

    private void EndLine()
    {
        WriteLine();
        _output.Append(NewLine);
    }

    // The new page starts just before its first line, so that the text never ends with an empty page.
    private void WriteLine()
    {
        if (_linesInPage == _height)
            EndPage();
        _output.Append(_line);
        _line.Clear();
        _linesInPage++;
    }

    private void EndPage()
    {
        if (_linesInPage == 0)
            return;
        _output.Append(FormFeed);
        _linesInPage = 0;
    }
}