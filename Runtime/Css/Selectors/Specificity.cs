#nullable enable
using System;

namespace HtmlUi.Css;

/// <summary>Adds up how strong a selector is: ids, then classes, then tags, each in a column of its own.</summary>
internal static class Specificity
{
    public const int Id = 65536, Class = 256, Tag = 1;

    private const int ColumnMax = 255;

    /// <summary>A full column stays full, so that no number of classes is ever as strong as an id.</summary>
    public static int Add(int left, int right)
        => (left / Id + right / Id) * Id
            + Math.Min(left / Class % Class + right / Class % Class, ColumnMax) * Class
            + Math.Min(left % Class + right % Class, ColumnMax);
}
