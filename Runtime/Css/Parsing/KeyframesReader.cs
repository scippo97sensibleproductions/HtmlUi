#nullable enable
using System;
using System.Collections.Generic;
using System.Collections.Frozen;
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>Reads @keyframes blocks into offset-sorted frames.</summary>
internal sealed class KeyframesReader(CssScanner s, string source, DiagnosticBag bag)
{
    // Unquoted CSS-wide keywords cannot name an animation; the quoted form stays a plain name.
    private static readonly FrozenSet<string> ReservedNames =
        FrozenSet.Create(StringComparer.OrdinalIgnoreCase, "none", "initial", "inherit", "unset");

    /// <summary>Parses the block after the @keyframes keyword; returns null when unrecoverable.</summary>
    internal KeyframesRule? Read()
    {
        string? name = ReadName();
        if (name == null) return null;
        s.SkipWsAndComments();
        if (s.Eof || s.Cur != '{')
        {
            CssReports.SyntaxError(bag, source, "@keyframes without a block", "add a { ... } block with frame selectors", s.Line, s.Col);
            s.SkipAtRuleRest();
            return null;
        }
        int openLine = s.Line, openCol = s.Col;
        s.Advance();
        var frames = ReadFrames(openLine, openCol);
        return new KeyframesRule { Name = name, Frames = frames.ToArray() };
    }

    // Returns the animation name, or null after reporting a missing or reserved name.
    private string? ReadName()
    {
        s.SkipWsAndComments();
        int line = s.Line, col = s.Col;
        bool quoted = !s.Eof && s.Cur is '"' or '\'';
        string? name = s.ReadIdentOrString();
        if (name.Length == 0)
        {
            CssReports.SyntaxError(bag, source, "@keyframes without a name", "write a name such as @keyframes spin", line, col);
            SkipRest();
            return null;
        }
        if (!quoted && ReservedNames.Contains(name))
        {
            CssReports.SyntaxError(bag, source, "bad animation name", "choose another name", line, col);
            SkipRest();
            return null;
        }
        return name;
    }

    // Skips the block of a rejected @keyframes rule so following rules still parse.
    private void SkipRest()
    {
        s.SkipWsAndComments();
        if (!s.Eof && s.Cur == '{') s.SkipBlock();
        else s.SkipAtRuleRest();
    }

    // Reads frame selectors until the closing brace; a missing brace is reported at the opening one.
    private List<Keyframe> ReadFrames(int openLine, int openCol)
    {
        var frames = new List<Keyframe>();
        var decls = new DeclarationReader(s, source, bag);
        while (true)
        {
            s.SkipWsAndComments();
            if (s.Eof)
            {
                CssReports.SyntaxError(bag, source, "Missing }", "close the block with }", openLine, openCol);
                break;
            }
            if (s.Cur == '}') { s.Advance(); break; }
            ReadFrame(frames, decls);
        }
        return frames;
    }

    // Reads one selector and its declaration block, inserting a frame per offset.
    private void ReadFrame(List<Keyframe> frames, DeclarationReader decls)
    {
        int fLine = s.Line, fCol = s.Col;
        var sel = s.ConsumeUntil("{;}");
        string offsetsText = s.Text[sel.Start..sel.End];
        if (sel.Stop != '{')
        {
            CssReports.SyntaxError(bag, source, "keyframe without a block", "add a { ... } block after the frame selector", fLine, fCol);
            if (sel.Stop == ';') s.Advance();
            return;
        }
        int frameOpenLine = s.Line, frameOpenCol = s.Col;
        s.Advance();
        var block = decls.ReadBlock(frameOpenLine, frameOpenCol);
        if (!TryParseOffsetList(offsetsText, out var offsets))
        {
            CssReports.SyntaxError(bag, source, "bad keyframe selector", "use from, to or percentages such as 50%", fLine, fCol);
            return;
        }
        for (int i = 0; i < offsets.Length; i++)
            Insert(frames, new Keyframe { Offset = offsets[i], Declarations = block });
    }

    /// <summary>Places a frame behind every frame with a smaller or equal offset so equal-offset frames keep source order.</summary>
    private static void Insert(List<Keyframe> frames, Keyframe frame)
    {
        int i = frames.Count;
        while (i > 0 && frames[i - 1].Offset > frame.Offset) i--;
        frames.Insert(i, frame);
    }

    /// <summary>Parses a comma list of from/to/percentages into 0..1 offsets; false on any bad part.</summary>
    private static bool TryParseOffsetList(string text, out float[] offsets)
    {
        offsets = [];
        if (!TopLevelSplit.TrySplit(DeclarationValue.StripComments(text), ',', out string[] parts)) return false;
        var list = new List<float>();
        for (int i = 0; i < parts.Length; i++)
        {
            string p = parts[i].Trim();
            if (p.Length == 0) return false;
            if (p.Equals("from", System.StringComparison.OrdinalIgnoreCase)) { list.Add(0f); continue; }
            if (p.Equals("to", System.StringComparison.OrdinalIgnoreCase)) { list.Add(1f); continue; }
            if (ValueTokenizer.TryReadDimension(p, out float v, out string unit) && unit == "%" && v is >= 0f and <= 100f)
            {
                list.Add(v / 100f);
                continue;
            }
            return false;
        }
        offsets = list.Count > 0 ? list.ToArray() : [];
        return offsets.Length > 0;
    }
}
