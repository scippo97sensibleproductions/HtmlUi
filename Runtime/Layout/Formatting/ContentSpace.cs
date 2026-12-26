#nullable enable
namespace HtmlUi.Layout;

/// <summary>Content-box size a formatting context fills; a NaN height means "as tall as the content".</summary>
internal readonly record struct ContentSpace(float Width, float Height)
{
    /// <summary>True when percentages and flexible heights can resolve against Height.</summary>
    public bool HasHeight => !float.IsNaN(Height);
}
