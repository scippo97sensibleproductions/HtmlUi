#nullable enable
namespace HtmlUi.Paint;

/// <summary>Caret and selected range of a text field that is being edited, as positions in its value.</summary>
public readonly record struct TextSelection(int Start, int End, int Caret, bool ShowsCaret);
