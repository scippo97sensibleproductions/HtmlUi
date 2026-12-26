#nullable enable
using System.Collections.Generic;
using System.Collections.Immutable;

namespace HtmlUi.Css;

/// <summary>Parses the background shorthand into layers, delegating each part to its own parser.</summary>
internal static class BackgroundShorthandParser
{
    /// <summary>Parses the shorthand; a colour is legal only in the final layer.</summary>
    public static bool TryParse(string text, in ValueContext context, out ImmutableArray<BackgroundLayer> layers, out Color4 color)
    {
        layers = [];
        color = Color4.Transparent;
        if (string.IsNullOrWhiteSpace(text)) return false;
        if (!TopLevelSplit.TrySplit(text, ',', out string[] parts)) return false;
        var list = new List<BackgroundLayer>();
        for (int i = 0; i < parts.Length; i++)
        {
            bool isLast = i == parts.Length - 1;
            if (!TryParseLayer(parts[i], context, isLast, out BackgroundLayer layer, out Color4? layerColor))
                return false;
            if (layerColor.HasValue)
            {
                if (!isLast) return false;
                color = layerColor.Value;
            }
            list.Add(layer);
        }
        layers = [.. list];
        return true;
    }

    /// <summary>Parses one comma-separated layer; the colour is only taken from the final layer.</summary>
    private static bool TryParseLayer(string part, in ValueContext context, bool isLast, out BackgroundLayer layer, out Color4? layerColor)
    {
        layer = Initial;
        layerColor = null;
        if (!TopLevelSplit.TryTokensWithSlash(part, out string[] tokens) || tokens.Length == 0) return false;
        var builder = new LayerBuilder();
        for (int i = 0; i < tokens.Length; i++)
        {
            if (tokens[i] == "/")
            {
                if (!builder.TrySize(tokens, ref i, context)) return false;
                continue;
            }
            if (!builder.TryToken(tokens[i], tokens, ref i, context, isLast))
                return false;
        }
        if (!builder.TryFinish(context)) return false;
        (layer, layerColor) = (builder.Layer, builder.Color);
        return true;
    }

    /// <summary>Initial part values every parsed layer starts from.</summary>
    private static readonly BackgroundLayer Initial = new()
    {
        Image = null,
        SizeMode = BackgroundSizeMode.Auto,
        SizeX = Length.Auto,
        SizeY = Length.Auto,
        PositionX = Length.FromPercent(0f),
        PositionY = Length.FromPercent(0f),
        RepeatX = BackgroundRepeat.Repeat,
        RepeatY = BackgroundRepeat.Repeat,
    };

    /// <summary>Accumulates one layer's parts and rejects a second value for any single part.</summary>
    private sealed class LayerBuilder
    {
        private BackgroundLayer layer = Initial;
        private bool imageSeen;
        private bool sizeSeen;
        private bool repeatSeen;
        private readonly List<string> positionTokens = [];

        /// <summary>The layer built so far.</summary>
        public BackgroundLayer Layer => layer;

        /// <summary>The layer colour, when the shorthand carried one.</summary>
        public Color4? Color { get; private set; }

        /// <summary>Reads the size group after a slash token.</summary>
        public bool TrySize(string[] tokens, ref int index, in ValueContext context)
        {
            if (sizeSeen) return false;
            sizeSeen = true;
            return BackgroundSizeParser.TryParseGroup(tokens, ref index, context, ref layer);
        }

        /// <summary>Consumes one shorthand token as image, repeat, colour or a position value.</summary>
        public bool TryToken(string token, string[] tokens, ref int index, ValueContext context, bool isLast)
        {
            string lower = token.ToLowerInvariant();
            if (lower == "none") return TryImage(null);
            if (CssImageParser.IsImageToken(token))
            {
                if (!CssImageParser.TryParse(token, context, out CssImage? image)) return false;
                return TryImage(image);
            }
            if (BackgroundRepeatParser.IsKeyword(lower))
            {
                if (!BackgroundRepeatParser.TryParseGroup(tokens, ref index, out BackgroundRepeat x, out BackgroundRepeat y)) return false;
                if (repeatSeen) return false;
                repeatSeen = true;
                layer = layer with { RepeatX = x, RepeatY = y };
                return true;
            }
            if (ColorParser.TryParse(token, context, out Color4 parsed))
            {
                if (!isLast || Color.HasValue) return false;
                Color = parsed;
                return true;
            }
            if (PositionParser.IsKeyword(token) || LengthParser.LooksNumeric(token))
            {
                positionTokens.Add(token);
                return true;
            }
            return false;
        }

        /// <summary>Applies the collected position tokens, if any, to the layer.</summary>
        public bool TryFinish(in ValueContext context)
        {
            if (positionTokens.Count == 0) return true;
            if (!PositionParser.TryParse([.. positionTokens], context, out Length x, out Length y)) return false;
            layer = layer with { PositionX = x, PositionY = y };
            return true;
        }

        /// <summary>Stores the layer image once (or the <c>none</c> keyword as no image).</summary>
        private bool TryImage(CssImage? image)
        {
            if (imageSeen) return false;
            imageSeen = true;
            layer = layer with { Image = image };
            return true;
        }
    }
}
