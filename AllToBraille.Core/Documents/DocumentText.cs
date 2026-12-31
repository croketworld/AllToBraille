namespace AllToBraille.Core.Documents;

/// <summary>The text of a document and what could not be read of it.</summary>
/// <param name="Text">The text, never empty.</param>
/// <param name="PagesWithoutText">How many pages of a PDF are only an image, usually scanned.</param>
public sealed record DocumentText(string Text, int PagesWithoutText);
