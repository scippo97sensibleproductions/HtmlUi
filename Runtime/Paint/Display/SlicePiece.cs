#nullable enable
namespace HtmlUi.Paint;

/// <summary>One piece of a tile along one axis: its place, what it shows of the picture, and the edges at which it fades out.</summary>
internal readonly record struct SlicePiece(float From, float To, float U0, float U1, float EdgeFrom, float EdgeTo);
