#nullable enable
using System;
using System.Globalization;
using HtmlUi.Dom;

namespace HtmlUi.Engine;

/// <summary>The design size of a page and how it maps to the screen.</summary>
internal readonly record struct ViewportScale(float DesignWidth, float DesignHeight)
{
    private const float DefaultWidth = 1920f;
    private const float DefaultHeight = 1080f;

    /// <summary>Reads width and height from the viewport meta tag.</summary>
    public static ViewportScale Of(Document document)
    {
        float width = DefaultWidth, height = DefaultHeight;
        foreach (var element in document.Elements)
        {
            if (element.TagName != "meta" || !IsName(element.GetAttribute("name"), "viewport")) continue;
            foreach (string part in (element.GetAttribute("content") ?? "").Split(','))
            {
                if (part.Split('=', StringSplitOptions.TrimEntries) is not [var name, var text]) continue;
                if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float value) || !(value is >= 1f and < 100000f)) continue;
                if (IsName(name, "width")) width = value;
                if (IsName(name, "height")) height = value;
            }
        }
        return new ViewportScale(width, height);
    }

    private static bool IsName(string? text, string name) => string.Equals(text?.Trim(), name, StringComparison.OrdinalIgnoreCase);

    /// <summary>Device px per CSS px, so that the design size fits on the screen.</summary>
    public float For(int deviceWidth, int deviceHeight) => Math.Min(deviceWidth / DesignWidth, deviceHeight / DesignHeight);
}
