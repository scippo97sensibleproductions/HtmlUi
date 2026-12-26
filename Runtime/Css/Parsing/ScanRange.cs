#nullable enable
namespace HtmlUi.Css;

/// <summary>
/// Raw text consumed up to a stop character. Stop is '(' or '[' when that bracket was never closed,
/// Unclosed is then its place; Stop is '\0' at the end of the text.
/// OpenString is the place of the first string that ends at a line break instead of a quote.
/// </summary>
internal readonly record struct ScanRange(int Start, int End, char Stop, ScannerMark Unclosed, ScannerMark? OpenString);
