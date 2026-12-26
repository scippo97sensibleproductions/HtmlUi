#nullable enable
namespace HtmlUi.Layout;

/// <summary>A place in the inline content: before Items[Item], or inside it when it is text and Char lies behind its start.</summary>
internal readonly record struct InlinePosition(int Item, int Char);
