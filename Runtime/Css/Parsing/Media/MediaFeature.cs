#nullable enable
namespace HtmlUi.Css;

/// <summary>One feature test inside a query with the value it compares to; without a test it is broken and never matches.</summary>
internal readonly record struct MediaFeature(MediaTest? Test, float Value, string? Text)
{
    /// <summary>A feature that was already reported as broken; it never matches.</summary>
    public static MediaFeature Broken => default;

    /// <summary>True when the feature parsed into a real test.</summary>
    public bool IsValid => Test != null;

    internal bool Matches(in MediaEnvironment environment) => Test?.Invoke(environment, this) == true;
}
