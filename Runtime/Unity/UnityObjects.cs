#nullable enable
using UnityEngine;

namespace HtmlUi.Unity;

/// <summary>Ends objects this package created.</summary>
internal static class UnityObjects
{
    /// <summary>Outside Play mode the usual delayed Destroy never happens, so it is done at once there. Null is fine.</summary>
    public static void Release(Object? created)
    {
        if (created == null) return;
        if (Application.isPlaying) Object.Destroy(created);
        else Object.DestroyImmediate(created);
    }
}
