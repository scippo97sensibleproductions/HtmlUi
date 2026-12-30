#nullable enable
using System.Collections.Generic;

namespace HtmlUi.Css;

/// <summary>One @font-face declaration binding a family/weight/style to font sources.</summary>
public sealed record FontFaceRule
{
    /// <summary>Family name this face registers under.</summary>
    public string Family { get; init; } = "";

    /// <summary>Numeric weight (400 normal, 700 bold).</summary>
    public int Weight { get; init; }

    /// <summary>True for italic/oblique faces.</summary>
    public bool Italic { get; init; }

    /// <summary>Sources in order; the first that loads wins.</summary>
    public IReadOnlyList<FontSource> Sources { get; init; } = [];

    /// <summary>Folder of the stylesheet, so relative font paths resolve against it.</summary>
    public string BasePath { get; init; } = "";
}
