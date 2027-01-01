#nullable enable
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>
/// The computed styles of an element. A style object stays the same
/// for as long as the element has one, only its values change, so boxes that refer to it are always up to date.
/// </summary>
public sealed class ElementStyles
{
    /// <summary>Where styles live on elements; the key is private so only this layer reads them.</summary>
    private static readonly ElementData<ElementStyles> Data = new();

    /// <summary>The element's own style, or null before the first compute or after removal.</summary>
    public ComputedStyle? Main { get; internal set; }

    /// <summary>Style of ::before, or null when there is none.</summary>
    public ComputedStyle? Before { get; internal set; }

    /// <summary>Style of ::after, or null when there is none.</summary>
    public ComputedStyle? After { get; internal set; }

    /// <summary>Style of the list of a select, which its options inherit from; null for every other element.</summary>
    public ComputedStyle? Picker { get; internal set; }

    /// <summary>Style of the arrow of a select, or null when there is none.</summary>
    public ComputedStyle? PickerIcon { get; internal set; }

    /// <summary>Style of a field's placeholder text (::placeholder), or null when none was given.</summary>
    public ComputedStyle? Placeholder { get; internal set; }

    /// <summary>Style of selected text (::selection): its background and colour, or null when none was given.</summary>
    public ComputedStyle? Selection { get; internal set; }

    /// <summary>True while the list of a select is shown.</summary>
    public bool IsPickerRendered { get; internal set; }

    /// <summary>False inside display: none, where nothing plays.</summary>
    public bool IsRendered { get; internal set; }

    /// <summary>Remembers what the main style was computed from, so unchanged styles are not redone.</summary>
    internal StyleSlot MainSlot { get; } = new();

    /// <summary>Same for ::before.</summary>
    internal StyleSlot BeforeSlot { get; } = new();

    /// <summary>Same for ::after.</summary>
    internal StyleSlot AfterSlot { get; } = new();

    /// <summary>Same for ::picker(select).</summary>
    internal StyleSlot PickerSlot { get; } = new();

    /// <summary>Same for ::picker-icon.</summary>
    internal StyleSlot PickerIconSlot { get; } = new();

    /// <summary>Same for ::placeholder.</summary>
    internal StyleSlot PlaceholderSlot { get; } = new();

    /// <summary>Same for ::selection.</summary>
    internal StyleSlot SelectionSlot { get; } = new();

    /// <summary>The styles of an element, or null when none were computed yet.</summary>
    public static ElementStyles? Find(Element element) => Data.Get(element);

    /// <summary>Returns the styles computed for an element, creating empty ones on first use.</summary>
    public static ElementStyles Of(Element element)
    {
        var styles = Data.Get(element);
        if (styles == null) Data.Set(element, styles = new ElementStyles());
        return styles;
    }
}
