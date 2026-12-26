#nullable enable
using UnityEngine;

namespace HtmlUi.Unity;

/// <summary>The clipboard of the operating system.</summary>
internal sealed class SystemClipboard : IHtmlUiClipboard
{
    /// <summary>GUIUtility.systemCopyBuffer, verbatim.</summary>
    public string Text { get => GUIUtility.systemCopyBuffer; set => GUIUtility.systemCopyBuffer = value; }
}
