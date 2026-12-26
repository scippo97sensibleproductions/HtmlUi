#nullable enable
namespace HtmlUi.Css;

/// <summary>One property transition; a property change only repaints while it runs.</summary>
public sealed record TransitionSpec
{
    /// <summary>CSS property name, or <c>all</c>.</summary>
    public string Property { get; init; } = "";

    /// <summary>Seconds the change takes; 0 wins instantly.</summary>
    public float Duration { get; init; }

    /// <summary>Seconds to wait before the change starts; negative starts partway.</summary>
    public float Delay { get; init; }

    /// <summary>Pace of the interpolation.</summary>
    public Easing Easing { get; init; } = Easing.Ease;
}
