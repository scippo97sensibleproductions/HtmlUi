#nullable enable
using System.Collections.Generic;
using System.Linq;
using HtmlUi.Dom;

namespace HtmlUi.Engine;

/// <summary>Reports attributes that name an element which the page does not have; such a button or label would silently do nothing.</summary>
internal static class ReferenceChecks
{
    /// <summary>Warns HTML008 for every reference attribute whose id does not resolve (or resolves wrongly).</summary>
    public static void Report(Document document, string page)
    {
        Dictionary<string, Element>? byId = null;
        foreach (var element in document.Elements)
        {
            foreach (var (name, value) in element.Attributes)
            {
                if (!IsReference(element, name) || IdIn(name, value) is not { Length: > 0 } id) continue;
                byId ??= document.Elements.Where(static e => !string.IsNullOrEmpty(e.Id)).DistinctBy(static e => e.Id).ToDictionary(static e => e.Id);
                if (Problem(name, id, byId) is not { } problem) continue;
                document.Diagnostics.Warn("HTML008", $"{name}=\"{value}\" {problem}", HintFor(id, byId), page, element.SourceLine, element.SourceColumn);
            }
        }
    }

    /// <summary>Attributes that name an element by id: commandfor, data-cancel/data-nav-*, label for.</summary>
    private static bool IsReference(Element element, string attribute)
        => attribute is "commandfor" or "data-cancel" or "data-nav-left" or "data-nav-right" or "data-nav-up" or "data-nav-down"
            || attribute == "for" && element.TagName == "label";

    /// <summary>The attributes of HTML take an id as it is; ours also allow a # in front, and "none".</summary>
    private static string IdIn(string attribute, string value)
    {
        if (!attribute.StartsWith("data-", System.StringComparison.Ordinal)) return value;
        string id = value.Trim().TrimStart('#');
        return id.Equals("none", System.StringComparison.OrdinalIgnoreCase) ? "" : id;
    }

    /// <summary>Why the reference is wrong, or null when it resolves correctly.</summary>
    private static string? Problem(string attribute, string id, Dictionary<string, Element> byId)
    {
        if (!byId.TryGetValue(id, out var target)) return "names no element of the page";
        if (attribute == "commandfor" && target.TagName != "dialog") return $"names a <{target.TagName}>, not a <dialog>";
        return attribute == "for" && !FormControls.IsControl(target) ? $"names a <{target.TagName}>, not an <input>, <button> or <select>" : null;
    }

    /// <summary>Suggestion for a broken reference: drop '#', or the nearest id.</summary>
    private static string HintFor(string id, Dictionary<string, Element> byId)
        => id.StartsWith('#') ? "write the id without #"
            : NameSuggestion.Best(id, byId.Keys) is { } meant && meant != id ? $"did you mean \"{meant}\"?" : "write the id of an element of this page";
}
