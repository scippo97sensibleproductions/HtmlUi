#nullable enable
namespace HtmlUi.Layout;

/// <summary>Margins of a flex item along one axis, in the direction of the container.</summary>
internal readonly record struct FlexMargins(float Start, float End, bool StartAuto = false, bool EndAuto = false)
{
    /// <summary>Both margins together.</summary>
    public float Sum => Start + End;

    /// <summary>How many of the two margins are auto.</summary>
    public int AutoCount => (StartAuto ? 1 : 0) + (EndAuto ? 1 : 0);

    /// <summary>Gives every auto margin the same share.</summary>
    public FlexMargins WithAuto(float share) => this with { Start = StartAuto ? share : Start, End = EndAuto ? share : End };
}
