#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Engine;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace HtmlUi.Unity;

/// <summary>Holds game-registered textures for runtime: URLs.</summary>
internal sealed class RuntimeTextures
{
    /// <summary>Registered textures by name (case-insensitive).</summary>
    private readonly Dictionary<string, Entry> registered = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Names changed since the last consume.</summary>
    private readonly HashSet<string> changed = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Registers or replaces a texture; true when layout may change.</summary>
    public bool Register(string name, Texture texture, bool everyFrame)
    {
        if (string.IsNullOrEmpty(name)) return false;
        bool had = registered.TryGetValue(name, out Entry? previous);
        if (texture == null)
        {
            registered.Remove(name);
            changed.Remove(name);
            return had;
        }
        bool layoutChanged = previous == null || previous.Texture == null
            || previous.Texture.width != texture.width || previous.Texture.height != texture.height;
        registered[name] = new Entry { Texture = texture, EveryFrame = everyFrame };
        changed.Add(name);
        return layoutChanged;
    }

    /// <summary>Removes a texture registration, for textures that are gone.</summary>
    public bool Unregister(string name)
    {
        if (string.IsNullOrEmpty(name)) return false;
        bool had = registered.Remove(name);
        changed.Remove(name);
        return had;
    }

    /// <summary>Marks a registered texture changed so the next frame redraws.</summary>
    public void MarkChanged(string name)
    {
        if (name != null && registered.ContainsKey(name)) changed.Add(name);
    }

    /// <summary>True when any texture changed or redraws every frame.</summary>
    public bool ConsumeChanged()
    {
        bool any = changed.Count > 0;
        if (!any)
        {
            foreach (var entry in registered.Values)
            {
                if (entry.EveryFrame && entry.Texture != null) { any = true; break; }
            }
        }
        changed.Clear();
        return any;
    }

    /// <summary>Resolves a runtime: address to its registration, or Missing.</summary>
    public ResolvedTexture Resolve(string address)
    {
        if (!RuntimeImage.TryGetName(address, out string? name)) return ResolvedTexture.Missing;
        if (!registered.TryGetValue(name, out Entry? entry) || entry.Texture == null) return ResolvedTexture.Missing;
        bool isSrgb = GraphicsFormatUtility.IsSRGBFormat(entry.Texture.graphicsFormat);
        // RenderTextures follow the platform UV origin; ordinary textures are top-left too.
        bool flipV = entry.Texture is RenderTexture ? SystemInfo.graphicsUVStartsAtTop : true;
        return new ResolvedTexture(entry.Texture, flipV, false, false, isSrgb);
    }

    /// <summary>Reports the size of a registered texture for layout.</summary>
    public bool TryGetSize(string address, out float width, out float height)
    {
        width = 0f;
        height = 0f;
        if (!RuntimeImage.TryGetName(address, out string? name)) return false;
        if (!registered.TryGetValue(name, out Entry? entry) || entry.Texture == null) return false;
        width = entry.Texture.width;
        height = entry.Texture.height;
        return width > 0f && height > 0f && float.IsFinite(width) && float.IsFinite(height);
    }

    /// <summary>One registered runtime texture.</summary>
    private sealed class Entry
    {
        /// <summary>Game-owned texture (never destroyed by HtmlUi).</summary>
        public required Texture Texture { get; init; }

        /// <summary>True to redraw every frame (video/minimap).</summary>
        public bool EveryFrame { get; init; }
    }
}
