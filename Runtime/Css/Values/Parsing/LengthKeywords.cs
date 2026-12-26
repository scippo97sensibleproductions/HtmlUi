#nullable enable
using System;

namespace HtmlUi.Css;

/// <summary>Which words a property takes in place of a length.</summary>
[Flags]
internal enum LengthKeywords
{
    Nothing = 0,
    Auto = 1,

    /// <summary>min-content, max-content and fit-content.</summary>
    ContentSizes = 2,
}
