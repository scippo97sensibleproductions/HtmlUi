#nullable enable
using System.Collections.Generic;

namespace HtmlUi.Text;

/// <summary>One 2048x2048 coverage page; Version bumps let the renderer re-upload changed pages only.</summary>
public sealed class AtlasPage
{
    /// <summary>Page number within the atlas.</summary>
    public int Index { get; init; }

    /// <summary>Coverage bytes, one per texel, row 0 at the top.</summary>
    public IReadOnlyList<byte> Pixels { get; init; } = [];

    /// <summary>Upload counter; the renderer re-uploads a page only when this changed.</summary>
    public int Version { get; internal set; }
}
