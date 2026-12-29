#nullable enable
namespace HtmlUi.Paint;

/// <summary>A part of the picture along one axis. The caller cuts it out of the picture: nothing beside it may show.</summary>
internal readonly record struct SliceSource(float From, float To, float Texel);
