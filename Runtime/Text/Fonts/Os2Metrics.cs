#nullable enable
namespace HtmlUi.Text;

/// <summary>OS/2 vertical metrics.</summary>
internal readonly record struct Os2Metrics(short TypoAscender, short TypoDescender, short TypoLineGap, ushort WinAscent, ushort WinDescent, bool UseTypoMetrics);
