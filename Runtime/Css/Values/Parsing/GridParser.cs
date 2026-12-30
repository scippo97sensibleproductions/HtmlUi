#nullable enable
using System.Collections.Immutable;

namespace HtmlUi.Css;

/// <summary>Reads the track lists and line numbers of a grid. Named lines, named areas and subgrid are refused.</summary>
internal static class GridParser
{
    /// <summary>Limit for written tracks and line numbers; a typing mistake must not make a page hang.</summary>
    public const int MaxTracks = 1000;

    /// <summary><c>none</c>, or tracks with at most one auto-fill or auto-fit among them.</summary>
    public static bool Template(string text, in ValueContext context, out GridTemplate value)
    {
        value = GridTemplate.None;
        if (Parse.IsKeyword(text, "none")) return true;
        var leading = ImmutableArray.CreateBuilder<GridTrackSize>();
        var trailing = ImmutableArray.CreateBuilder<GridTrackSize>();
        ImmutableArray<GridTrackSize> repeated = [];
        var kind = GridRepeat.None;
        foreach (string token in TopLevelSplit.Tokens(text))
        {
            var target = kind == GridRepeat.None ? leading : trailing;
            if (Track(token, context, out var track)) target.Add(track);
            else if (!TryRepeat(token, context, out int count, out var found, out var tracks)) return false;
            else if (found == GridRepeat.None)
            {
                if (target.Count + (long)count * tracks.Length > MaxTracks) return false;
                for (int i = 0; i < count; i++) target.AddRange(tracks);
            }
            else if (kind != GridRepeat.None) return false;
            else (kind, repeated) = (found, tracks);
        }
        int total = leading.Count + repeated.Length + trailing.Count;
        if (total is 0 or > MaxTracks) return false;
        value = new GridTemplate(leading.ToImmutable(), kind, repeated, trailing.ToImmutable());
        // How often a track fits is only known when all others have a size of their own.
        return kind == GridRepeat.None || (AreFixed(value.Leading) && AreFixed(value.Repeated) && AreFixed(value.Trailing));
    }

    /// <summary>One or more track sizes, for the tracks nobody wrote.</summary>
    public static bool Tracks(string text, in ValueContext context, out ImmutableArray<GridTrackSize> value)
    {
        value = [];
        string[] tokens = TopLevelSplit.Tokens(text);
        if (tokens.Length is 0 or > MaxTracks) return false;
        var tracks = ImmutableArray.CreateBuilder<GridTrackSize>(tokens.Length);
        foreach (string token in tokens)
        {
            if (!Track(token, context, out var track)) return false;
            tracks.Add(track);
        }
        value = tracks.ToImmutable();
        return true;
    }

    /// <summary><c>auto</c>, a line number other than 0, or <c>span</c> with a number of tracks.</summary>
    public static bool Line(string text, in ValueContext context, out GridLine value)
    {
        value = GridLine.Auto;
        if (Parse.IsKeyword(text, "auto")) return true;
        string[] tokens = TopLevelSplit.Tokens(text);
        if (tokens.Length == 1)
        {
            if (!Parse.Integer(tokens[0], context, out int line) || line is 0 or > MaxTracks or < -MaxTracks) return false;
            value = GridLine.At(line);
            return true;
        }
        if (tokens.Length != 2) return false;
        string number = Parse.IsKeyword(tokens[0], "span") ? tokens[1] : tokens[0];
        if (!Parse.IsKeyword(tokens[0], "span") && !Parse.IsKeyword(tokens[1], "span")) return false;
        if (!Parse.Integer(number, context, out int span) || span is < 1 or > MaxTracks) return false;
        value = GridLine.Span(span);
        return true;
    }

    /// <summary>One track: a size, a fraction, or minmax().</summary>
    private static bool Track(string text, in ValueContext context, out GridTrackSize value)
    {
        value = default;
        if (ValueTokenizer.TryGetFunctionArgs(text, out string name, out string args) && name == "minmax")
        {
            if (!TopLevelSplit.TrySplit(args, ',', out string[] parts) || parts.Length != 2) return false;
            // The smallest size cannot be a fraction: what is left over is only known afterwards.
            if (!Breadth(parts[0], context, out var min) || min.Flex != null || !Breadth(parts[1], context, out var max)) return false;
            value = new GridTrackSize(min.Min, max.Max, max.Flex);
            return true;
        }
        return Breadth(text, context, out value);
    }

    /// <summary>A size or a fraction such as 2fr.</summary>
    private static bool Breadth(string text, in ValueContext context, out GridTrackSize value)
    {
        value = default;
        if (ValueTokenizer.TryReadDimension(text, out float number, out string unit) && unit.Equals("fr", System.StringComparison.OrdinalIgnoreCase))
        {
            value = GridTrackSize.Fraction(number);
            return number >= 0f;
        }
        if (!Parse.Size(text, context, out Length size) || size.Kind == LengthKind.FitContent) return false;
        value = GridTrackSize.Of(size);
        return true;
    }

    /// <summary>repeat() with a number, auto-fill or auto-fit; the count is 0 for the last two.</summary>
    private static bool TryRepeat(string text, in ValueContext context, out int count, out GridRepeat kind, out ImmutableArray<GridTrackSize> tracks)
    {
        (count, kind, tracks) = (0, GridRepeat.None, []);
        if (!ValueTokenizer.TryGetFunctionArgs(text, out string name, out string args) || name != "repeat") return false;
        int comma = args.IndexOf(',', System.StringComparison.Ordinal);
        if (comma < 0 || !Tracks(args[(comma + 1)..], context, out tracks)) return false;
        string times = args[..comma];
        if (Parse.IsKeyword(times, "auto-fill")) kind = GridRepeat.Fill;
        else if (Parse.IsKeyword(times, "auto-fit")) kind = GridRepeat.Fit;
        else return Parse.Integer(times, context, out count) && count is >= 1 and <= MaxTracks;
        return true;
    }

    /// <summary>True when every track has a length on at least one side and no side that only the content decides alone.</summary>
    private static bool AreFixed(ImmutableArray<GridTrackSize> tracks)
    {
        foreach (var track in tracks)
            if (track.Min.Kind != LengthKind.Value && (track.Flex != null || track.Max.Kind != LengthKind.Value)) return false;
        return true;
    }
}
