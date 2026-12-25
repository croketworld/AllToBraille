namespace AllToBraille.Core.Braille;

internal enum BrailleUnitKind
{
    /// <summary>Cells that must stay together, such as a letter and its capital sign.</summary>
    Cells,

    /// <summary>Cells of an address, which is divided without a hyphen.</summary>
    AddressCells,

    /// <summary>A blank where a line can end.</summary>
    Space,

    /// <summary>A place inside a word where a line can end without a hyphen.</summary>
    BreakOpportunity,

    /// <summary>The end of a line of the text; the cells hold the original characters.</summary>
    LineBreak,

    PageBreak
}

/// <summary>The smallest piece of a translation.</summary>
/// <param name="Cells">One character for each cell, whose value is the dot pattern from 0 to 63.</param>
/// <param name="Kind">What the piece is.</param>
internal readonly record struct BrailleUnit(string Cells, BrailleUnitKind Kind);