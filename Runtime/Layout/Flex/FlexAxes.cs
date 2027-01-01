#nullable enable
using HtmlUi.Css;

namespace HtmlUi.Layout;

/// <summary>Main and cross dimension of a flex container and whether they run backwards.</summary>
internal readonly record struct FlexAxes(BoxAxis Main, bool MainReversed, bool CrossReversed)
{
    /// <summary>Cross axis, always the other one.</summary>
    public BoxAxis Cross => Main.Other;

    public static FlexAxes Of(ComputedStyle style)
    {
        bool horizontal = style.FlexDirection is FlexDirection.Row or FlexDirection.RowReverse;
        bool reversed = style.FlexDirection is FlexDirection.RowReverse or FlexDirection.ColumnReverse
            ^ (horizontal && style.Direction == Direction.Rtl);
        return new(new BoxAxis(horizontal), reversed, style.FlexWrap == FlexWrap.WrapReverse);
    }

    /// <summary>Margins along the main axis, start first in reading direction.</summary>
    public FlexMargins MainMargins(LayoutBox box) => MarginsAlong(Main, MainReversed, box);

    /// <summary>Margins along the cross axis.</summary>
    public FlexMargins CrossMargins(LayoutBox box) => MarginsAlong(Cross, CrossReversed, box);

    /// <summary>Layout input of an item with a known main size and, once stretched, a known cross size.</summary>
    public LayoutInput InputFor(in ContentSpace space, float? main, float? cross = null, bool ignoreOwnHeight = false) => new(
        space.Width, space.Height, space.Width, WidthMode.ShrinkToFit,
        Main.Horizontal ? main : cross, Main.Horizontal ? cross : main, ignoreOwnHeight);

    /// <summary>Reads start/end margins along an axis, swapped when the direction runs backwards.</summary>
    private static FlexMargins MarginsAlong(BoxAxis axis, bool reversed, LayoutBox box)
    {
        var margins = new FlexMargins(axis.MarginStart(box), axis.MarginEnd(box), axis.IsMarginStartAuto(box), axis.IsMarginEndAuto(box));
        return reversed ? new(margins.End, margins.Start, margins.EndAuto, margins.StartAuto) : margins;
    }
}
