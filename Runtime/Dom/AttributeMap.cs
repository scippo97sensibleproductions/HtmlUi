#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;

namespace HtmlUi.Dom;

/// <summary>Insertion-ordered attribute storage; the single view the element exposes as Attributes.</summary>
internal sealed class AttributeMap : IReadOnlyDictionary<string, string>
{
    /// <summary>Values by (lower-cased) name.</summary>
    private readonly Dictionary<string, string> values = new(StringComparer.Ordinal);

    /// <summary>Names in first-insertion order.</summary>
    private readonly List<string> names = [];

    /// <summary>Number of attributes.</summary>
    public int Count => names.Count;

    /// <summary>Attribute names in insertion order.</summary>
    public IEnumerable<string> Keys => names;

    public IEnumerable<string> Values
    {
        get
        {
            foreach (string name in names) yield return values[name];
        }
    }

    public string this[string key] => values[key];

    /// <summary>Stores a value, keeping the first insertion position; false when nothing changed.</summary>
    internal bool Set(string key, string value)
    {
        if (values.TryGetValue(key, out string? old) && string.Equals(old, value, StringComparison.Ordinal)) return false;
        if (!values.ContainsKey(key)) names.Add(key);
        values[key] = value;
        return true;
    }

    /// <summary>Removes a value; false when the key was absent.</summary>
    internal bool Remove(string key)
    {
        if (!values.Remove(key)) return false;
        names.Remove(key);
        return true;
    }

    /// <summary>True when an attribute with this (already lower-cased) name exists.</summary>
    public bool ContainsKey(string key) => values.ContainsKey(key);

    /// <summary>Looks up an attribute; the out value is empty, never null, when the name is absent.</summary>
    public bool TryGetValue(string key, out string value)
    {
        bool found = values.TryGetValue(key, out string? foundValue);
        value = foundValue ?? "";
        return found;
    }

    /// <summary>Enumerates name/value pairs in insertion order.</summary>
    public IEnumerator<KeyValuePair<string, string>> GetEnumerator()
    {
        foreach (string name in names) yield return new KeyValuePair<string, string>(name, values[name]);
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Raw insertion order for cloning and serialisation.</summary>
    internal IReadOnlyList<string> Names => names;

    /// <summary>Copies entries into another map without touching the source element.</summary>
    internal void CopyTo(AttributeMap target)
    {
        foreach (string name in names) target.Set(name, values[name]);
    }
}