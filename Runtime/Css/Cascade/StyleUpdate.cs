#nullable enable
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>Brings an existing style object up to date.</summary>
internal static class StyleUpdate
{
    /// <summary>Moving only paints, but having a transform at all decides where the absolute and fixed boxes inside are placed.</summary>
    public const DirtyKind TransformAppeared = DirtyKind.Layout;

    /// <summary>Takes over every value that differs and returns what has to be redone because of it.</summary>
    public static DirtyKind Apply(ComputedStyle target, ComputedStyle now, out bool isDifferent, out bool changedInherited)
    {
        var changes = DirtyKind.None;
        changedInherited = false;
        bool hadTransform = target.HasTransform;
        foreach (var longhand in PropertyTable.Longhands)
        {
            if (longhand.AreEqual(target, now)) continue;
            longhand.Copy(now, target);
            changes |= longhand.Affects;
            changedInherited |= longhand.Inherited;
        }
        if (target.HasTransform != hadTransform) changes |= TransformAppeared;
        bool variablesChanged = !ReferenceEquals(target.Variables, now.Variables);
        changedInherited |= variablesChanged;
        isDifferent = changes != DirtyKind.None || variablesChanged;
        target.Variables = now.Variables;
        return changes;
    }
}
