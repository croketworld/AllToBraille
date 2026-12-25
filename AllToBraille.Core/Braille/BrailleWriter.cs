namespace AllToBraille.Core.Braille;

/// <summary>Collects the pieces of a translation.</summary>
internal sealed class BrailleWriter
{
    private const int LeftColumn = 0b000111;

    private readonly List<BrailleUnit> _units = [];
    private readonly SortedSet<string> _inexact = new(StringComparer.Ordinal);
    private bool _needsFreeColumn;

    internal IReadOnlyList<BrailleUnit> Units => _units;

    internal IReadOnlyList<string> InexactCharacters => [.. _inexact];

    /// <summary>Turns dot numbers such as <c>46-145</c> into cells.</summary>
    internal static string Dots(string dots) =>
        string.Concat(dots.Split('-').Select(static cell => (char)cell.Where(static dot => dot != '0').Sum(static dot => 1 << (dot - '1'))));

    internal void Add(string cells, BrailleUnitKind kind = BrailleUnitKind.Cells)
    {
        if (cells.Length == 0)
            return;
        if (_needsFreeColumn && (cells[0] & LeftColumn) != 0)
            _units.Add(new("\0", BrailleUnitKind.Cells));
        _needsFreeColumn = false;
        _units.Add(new(cells, kind));
    }

    /// <summary>Adds a sign that needs the nearest column of the next cell to be free.</summary>
    internal void AddBeforeFreeColumn(string cells)
    {
        Add(cells);
        _needsFreeColumn = true;
    }

    internal void AddSpace() => AddSeparator("\0", BrailleUnitKind.Space);

    internal void AddFixedSpace() => AddSeparator("\0", BrailleUnitKind.Cells);

    internal void AddLineBreak(string original) => AddSeparator(original, BrailleUnitKind.LineBreak);

    internal void AddPageBreak() => AddSeparator(string.Empty, BrailleUnitKind.PageBreak);

    internal void AllowBreak() => _units.Add(new(string.Empty, BrailleUnitKind.BreakOpportunity));

    internal void ReportInexact(string character) => _inexact.Add(character);

    private void AddSeparator(string cells, BrailleUnitKind kind)
    {
        _needsFreeColumn = false;
        _units.Add(new(cells, kind));
    }
}