#nullable enable
using System;
using HtmlUi.Dom;

namespace HtmlUi.Engine;

/// <summary>Resolves explicit directional hints stored on an element.</summary>
internal static class NavigationHints
{
    /// <summary>
    /// Reads the <c>data-nav-*</c> hint for <paramref name="direction"/>. True with a null
    /// target means movement stops (<c>none</c>); false means the caller falls back to
    /// spatial navigation because the hint is missing, blank, or names an unknown id.
    /// </summary>
    public static bool TryGet(Element from, NavDirection direction, out Element? target)
    {
        target = null;
        if (from is null) return false;

        string? attribute = direction switch
        {
            NavDirection.Left => "data-nav-left",
            NavDirection.Right => "data-nav-right",
            NavDirection.Up => "data-nav-up",
            NavDirection.Down => "data-nav-down",
            _ => null,
        };
        if (attribute is null) return false;

        string? raw = from.GetAttribute(attribute);
        if (raw is null) return false;

        string value = raw.Trim();
        if (value.Length == 0) return false;
        if (string.Equals(value, "none", StringComparison.OrdinalIgnoreCase)) return true;

        string id = value[0] == '#' ? value[1..].Trim() : value;
        if (id.Length == 0) return false;

        Element? found = from.OwnerDocument?.GetElementById(id);
        if (found is null) return false;

        target = found;
        return true;
    }
}
