#nullable enable

using System;
using System.Collections.Generic;

namespace HtmlUi.Dom;

/// <summary>Ordered class names of an element.</summary>
public sealed class ClassList
{
    private readonly List<string> names = [];

    internal Element? Owner;

    /// <summary>Class names in the order they were added; the same order used in the <c>class</c> attribute.</summary>
    public IReadOnlyList<string> Names => names;

    /// <summary>Reports whether a class is present.</summary>
    public bool Contains(string name) => name != null && names.Contains(name);

    /// <summary>Adds a class if it is not already there.</summary>
    public void Add(string name)
    {
        if (string.IsNullOrEmpty(name) || names.Contains(name)) return;
        names.Add(name);
        SyncToElement();
    }

    /// <summary>Removes a class if present.</summary>
    public void Remove(string name)
    {
        if (name == null || !names.Remove(name)) return;
        SyncToElement();
    }

    /// <summary>Toggles a class and returns the new presence.</summary>
    public bool Toggle(string name)
    {
        if (Contains(name)) { Remove(name); return false; }
        Add(name);
        return true;
    }

    /// <summary>Forces a class to the given presence.</summary>
    public void Set(string name, bool present)
    {
        if (present) Add(name); else Remove(name);
    }

    /// <summary>Replaces the contents from an attribute value without writing back.</summary>
    internal void ReplaceFromAttribute(string value)
    {
        names.Clear();
        if (string.IsNullOrEmpty(value)) return;
        var text = value.AsSpan();
        foreach (var part in text.SplitAny(" \t\n\r\f"))
        {
            if (text[part].IsEmpty) continue;
            string name = text[part].ToString();
            if (!names.Contains(name)) names.Add(name);
        }
    }

    /// <summary>Writes the names back into the owner's <c>class</c> attribute, which is the single source of truth selectors read.</summary>
    private void SyncToElement() => Owner?.SetClassAttributeFromList();
}