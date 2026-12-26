#nullable enable
namespace HtmlUi.Css;

/// <summary>A saved scanner position, so tentative reads can rewind.</summary>
internal readonly record struct ScannerMark(int Pos, int Line, int Col);
