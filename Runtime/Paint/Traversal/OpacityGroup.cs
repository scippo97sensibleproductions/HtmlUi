#nullable enable
using HtmlUi.Css;

namespace HtmlUi.Paint;

/// <summary>
/// A box with an opacity below 1 and all its descendants, which fade as one picture. They are always next to each
/// other in the paint order, because such a box is a stacking context.
/// </summary>
/// <param name="FirstStep">Index of the first paint step of the group.</param>
/// <param name="EndStep">Index after the last one.</param>
/// <param name="Opacity">Opacity of the box alone; the groups around it apply theirs on top.</param>
/// <param name="Filter">Filter functions of the box, applied to its layer when composited; null for plain opacity groups.</param>
internal readonly record struct OpacityGroup(int FirstStep, int EndStep, float Opacity, CssFilters? Filter = null);
