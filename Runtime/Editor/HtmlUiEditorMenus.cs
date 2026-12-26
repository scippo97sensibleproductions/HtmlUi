#nullable enable
using System.IO;
using HtmlUi.Unity;
using UnityEditor;
using UnityEngine;

namespace HtmlUi.Editor;

/// <summary>Editor shortcuts for finding the page folder, guide and reloading every view.</summary>
public static class HtmlUiEditorMenus
{
    /// <summary>Opens StreamingAssets/ui in the file manager.</summary>
    [MenuItem("Tools/HtmlUi/Open UI Folder")]
    public static void OpenUiFolder()
    {
        string folder = Path.Combine(Application.streamingAssetsPath, "ui");
        Directory.CreateDirectory(folder);
        EditorUtility.RevealInFinder(folder);
    }

    /// <summary>Opens the bundled guide in the default application.</summary>
    [MenuItem("Tools/HtmlUi/Open Guide")]
    public static void OpenGuide()
    {
        var info = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(HtmlUiView).Assembly);
        string? root = info != null ? info.resolvedPath : null;
        string? guide = root is { Length: > 0 } ? Path.Combine(root, "Documentation~", "guide.md") : null;
        if (string.IsNullOrEmpty(guide) || !File.Exists(guide))
        {
            Debug.LogWarning("HtmlUi guide not found. Look for Documentation~/guide.md inside the package folder.");
            return;
        }
        Application.OpenURL(new System.Uri(guide).AbsoluteUri);
    }

    /// <summary>Reloads every HtmlUiView in the open scenes.</summary>
    [MenuItem("Tools/HtmlUi/Reload Pages")]
    public static void ReloadPages()
    {
        var views = Object.FindObjectsByType<HtmlUiView>();
        for (int i = 0; i < views.Length; i++) views[i].Reload();
    }
}
