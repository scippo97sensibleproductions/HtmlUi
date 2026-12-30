#nullable enable
using System;

namespace HtmlUi.Dom;

/// <summary>
/// The key to one thing that a later layer remembers about every element. Whoever has the key can read and write it,
/// so a private key keeps the data out of reach of everybody else. The document tree does not know what the keys are for.
/// </summary>
public sealed class ElementData<T> where T : class
{
    /// <summary>Reads the value remembered for the element, or null when there is none.</summary>
    public T? Get(Element element)
    {
        ArgumentNullException.ThrowIfNull(element);
        // An element has two or three entries, so looking through them beats a dictionary.
        foreach (var (key, value) in element.Data)
            if (ReferenceEquals(key, this)) return (T?)value;
        return null;
    }

    /// <summary>Remembers a value for the element; null forgets it.</summary>
    public void Set(Element element, T? value)
    {
        ArgumentNullException.ThrowIfNull(element);
        var data = element.Data;
        for (int i = 0; i < data.Length; i++)
        {
            if (!ReferenceEquals(data[i].Key, this)) continue;
            data[i].Value = value;
            return;
        }
        element.Data = [.. data, (this, value)];
    }
}
