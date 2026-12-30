#nullable enable
using System;
using HtmlUi.Dom;

namespace HtmlUi.Engine;

/// <summary>Public radio-selection surface for hosts and tools; the input machinery stays internal.</summary>
public static class RadioGroup
{
    /// <summary>Checks a radio button, unchecking same-name radios in the same form scope.</summary>
    public static void Choose(Element radio)
    {
        ArgumentNullException.ThrowIfNull(radio);
        FormInput.Choose(radio);
    }
}
