#nullable enable
using HtmlUi.Css;

namespace HtmlUi.Layout;

/// <summary>
/// One flex item while its container is laid out. Sizes are border-box sizes. Start and end follow the direction of the
/// container: in row-reverse the start margin is the right one. Positions count from the start of the content box.
/// </summary>
internal sealed class FlexItem(LayoutBox box)
{
    /// <summary>The item's box.</summary>
    public LayoutBox Box => box;

    /// <summary>flex-grow factor.</summary>
    public float Grow { get; init; }

    /// <summary>flex-shrink factor.</summary>
    public float Shrink { get; init; }

    /// <summary>Flex base size, not limited by Min and Max.</summary>
    public float Base { get; init; }

    /// <summary>Minimum main size (border-box).</summary>
    public float Min { get; init; }

    /// <summary>Maximum main size (border-box); the layout limit by default.</summary>
    public float Max { get; init; } = BoxSizer.MaxSize;

    /// <summary>Padding and border along the main axis; that part of Base does not shrink.</summary>
    public float MainEdges { get; init; }

    /// <summary>Alignment in its line, with align-self auto and normal replaced by what they mean.</summary>
    public Align Align { get; init; } = Align.Stretch;

    /// <summary>Margins along the main axis; auto margins are 0 until they take their share.</summary>
    public FlexMargins MainMargins { get; set; }

    /// <summary>Margins along the cross axis.</summary>
    public FlexMargins CrossMargins { get; set; }

    /// <summary>Current main size (border-box).</summary>
    public float Main { get; set; }

    /// <summary>How far Min or Max moved the size it was offered last.</summary>
    public float Violation { get; set; }

    /// <summary>Used cross size (border-box).</summary>
    public float Cross { get; set; }

    /// <summary>Main-axis position from the content-box start.</summary>
    public float MainPosition { get; set; }

    /// <summary>Cross-axis position from the content-box start.</summary>
    public float CrossPosition { get; set; }

    /// <summary>From the item's cross-start border edge to its first baseline.</summary>
    public float Baseline { get; set; }

    /// <summary>First baseline from the top border edge after the final layout, for the baseline of the container.</summary>
    public float? TextBaseline { get; set; }

    /// <summary>True when the cross size is automatic, so that stretching applies.</summary>
    public bool HasAutoCross { get; init; }

    /// <summary>True when the item should stretch across its line.</summary>
    public bool Stretches => Align == Align.Stretch && HasAutoCross && CrossMargins.AutoCount == 0;

    /// <summary>True when the item aligns by baseline in its line.</summary>
    public bool SharesBaseline => Align == Align.Baseline && CrossMargins.AutoCount == 0;

    /// <summary>Base size within Min and Max; Min wins over Max.</summary>
    public float Hypothetical => Clamp(Base);

    /// <summary>Main size plus its main margins.</summary>
    public float OuterMain => Main + MainMargins.Sum;

    /// <summary>Cross size plus its cross margins.</summary>
    public float OuterCross => Cross + CrossMargins.Sum;

    public float Clamp(float size) => System.Math.Max(Min, System.Math.Min(size, Max));
}
