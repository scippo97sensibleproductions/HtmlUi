#nullable enable
namespace HtmlUi.Css;

/// <summary>One media query: a type plus feature tests, optionally negated by leading <c>not</c>.</summary>
internal readonly record struct MediaQuery(MediaType Type, MediaFeature[] Features, bool Negate)
{
    /// <summary>True when the type fits (all/screen) and every feature matches; <c>not</c> inverts the whole.</summary>
    internal bool Matches(in MediaEnvironment environment)
    {
        bool ok = Type is MediaType.All or MediaType.Screen;
        if (ok)
        {
            for (int i = 0; i < Features.Length; i++)
                if (!Features[i].Matches(environment)) { ok = false; break; }
        }
        return Negate ? !ok : ok;
    }
}
