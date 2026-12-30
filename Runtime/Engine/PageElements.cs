#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using HtmlUi.Dom;

namespace HtmlUi.Engine;

/// <summary>Shortcuts for the code that fills a page: finding elements and making copies of templates.</summary>
public static class PageElements
{
    /// <summary>The element with an id. Throws when there is none, and the message names the id that was probably meant.</summary>
    public static Element Get(this UiPage page, string id)
    {
        ArgumentNullException.ThrowIfNull(page);
        return page.Document.GetElementById(id) ?? throw new KeyNotFoundException(MissingMessage(page.Document, id));
    }

    /// <summary>
    /// Appends a copy of what is inside a template element to a parent, for lists that code fills. The template must
    /// contain exactly one element. Returns the copy, whose parts are best found by class with QuerySelector.
    /// </summary>
    public static Element AddFromTemplate(this UiPage page, string templateId, Element parent)
    {
        ArgumentNullException.ThrowIfNull(parent);
        var copy = page.CopyOfTemplate(templateId);
        parent.AppendChild(copy);
        return copy;
    }

    /// <summary>A copy of the one element in a template, not yet in the page.</summary>
    internal static Element CopyOfTemplate(this UiPage page, string templateId)
    {
        var template = page.Get(templateId);
        if (template.TagName != "template") throw new InvalidOperationException($"#{templateId} is a <{template.TagName}>, not a <template>.");
        if (template.FirstElementChild is not { NextElementSibling: null }) throw new InvalidOperationException($"<template id=\"{templateId}\"> must contain exactly one element.");
        return (Element)template.FirstElementChild!.CloneNode(deep: true);
    }

    /// <summary>Exception text naming the missing id, with the nearest existing one.</summary>
    private static string MissingMessage(Document document, string id)
    {
        var ids = document.Elements.Select(static e => e.Id).Where(static other => !string.IsNullOrEmpty(other));
        return $"The page has no element with id=\"{id}\"." + (NameSuggestion.Best(id, ids) is { } meant ? $" Did you mean \"{meant}\"?" : "");
    }
}
