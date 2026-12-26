#nullable enable
using UnityEngine;

namespace HtmlUi.Unity;

/// <summary>Single place that reads the clamped screen size.</summary>
internal static class ScreenSize
{
    /// <summary>Screen width clamped to a sane device range.</summary>
    public static int Width() => Mathf.Clamp(Screen.width, 1, 16384);

    /// <summary>Screen height clamped to a sane device range.</summary>
    public static int Height() => Mathf.Clamp(Screen.height, 1, 16384);
}
