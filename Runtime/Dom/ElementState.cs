#nullable enable
using System;

namespace HtmlUi.Dom;

/// <summary>
/// Transient pseudo-class state of an element, driven by input and focus. The style engine reads these
/// bits to answer <c>:hover</c>, <c>:focus</c> and friends; page code normally only reads state through
/// selectors. <see cref="Disabled"/> and <see cref="Checked"/> also mirror the <c>disabled</c>/<c>checked</c>
/// attributes. Setting a state to the value it already has must not dirty the document.
/// </summary>
[Flags]
public enum ElementState
{
    /// <summary>No state.</summary>
    None = 0,

    /// <summary>The pointer is over this element (or an ancestor of the hovered one).</summary>
    Hover = 1,

    /// <summary>The element is being pressed.</summary>
    Active = 2,

    /// <summary>The element has the keyboard/gamepad focus.</summary>
    Focus = 4,

    /// <summary>The focus should be visible, as after Tab or arrow navigation rather than a click.</summary>
    FocusVisible = 8,

    /// <summary>Disabled: no clicks and no focus.</summary>
    Disabled = 16,

    /// <summary>A checkbox or radio is checked.</summary>
    Checked = 32,

    /// <summary>This element or a descendant has the focus (<c>:focus-within</c>).</summary>
    FocusWithin = 64,

    /// <summary>The element is being dragged (<c>:dragging</c>).</summary>
    Dragging = 128,

    /// <summary>A drop here would be accepted (<c>:drag-over</c>).</summary>
    DragOver = 256,

    /// <summary>This is the copy that follows the pointer during a drag (<c>:drag-image</c>).</summary>
    DragImage = 512,

    /// <summary>The list of a select is open (<c>:open</c>).</summary>
    Open = 1024,
}
