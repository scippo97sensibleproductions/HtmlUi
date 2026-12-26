#nullable enable
using System.Diagnostics.CodeAnalysis;
namespace HtmlUi.Engine;

/// <summary>Fonts installed on the computer. Every page load asks on the thread it runs on, one at a time.</summary>
public interface ILocalFonts
{
    /// <summary>Reads the font file for a name as written in local(...).</summary>
    bool TryRead(string name, [NotNullWhen(true)] out byte[]? bytes);
}
