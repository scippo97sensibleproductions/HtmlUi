#nullable enable
namespace HtmlUi.Css;

/// <summary>What @media asks about: the size of the page in CSS px and the wishes of the player.</summary>
public readonly record struct MediaEnvironment(float Width, float Height, bool ReducedMotion = false);
