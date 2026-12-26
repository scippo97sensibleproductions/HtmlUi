#nullable enable
using System.Collections.Generic;
using System.Text;
using HtmlUi.Css;

namespace HtmlUi.Layout;

/// <summary>Flattens the inline children of a container by white-space rules plus text-transform rules.</summary>
internal static class InlineContentBuilder
{
    internal const int MaxDepth = 256;

    /// <summary>Returns the flattened content of the container children.</summary>
    public static InlineContent Build(LayoutBox container)
    {
        var content = new Accumulator();
        WalkChildren(container, 0, content);
        return new InlineContent(content.Text, content.ToArray());
    }

    /// <summary>Visits children in order, flattening inline subtrees.</summary>
    private static void WalkChildren(LayoutBox parent, int depth, Accumulator content)
    {
        var children = parent.ChildList;
        for (int i = 0; i < children.Count; i++)
        {
            LayoutBox child = children[i];
            int childDepth = depth + 1;
            if (childDepth > MaxDepth) continue;
            AppendChild(child, childDepth, content);
        }
    }

    /// <summary>Dispatches one child: text, out-of-flow marker, break, inline wrapper, or atomic box.</summary>
    private static void AppendChild(LayoutBox child, int depth, Accumulator content)
    {
        if (child.Kind == BoxKind.Text)
        {
            content.AppendText(child);
            return;
        }
        if (child.IsOutOfFlow)
        {
            content.AddMarker(InlineItemKind.OutOfFlow, child);
            return;
        }
        if (child.IsLineBreak)
        {
            content.AddBreak(child);
            return;
        }
        if (child.Display == Display.Inline && child.Replaced == null)
        {
            content.AddMarker(InlineItemKind.Open, child);
            WalkChildren(child, depth, content);
            content.AddMarker(InlineItemKind.Close, child);
            return;
        }
        content.AddAtomic(child);
    }

    /// <summary>Accumulates the flattened string plus its items, carrying the collapsed-space state between text boxes.</summary>
    private sealed class Accumulator
    {
        /// <summary>A tab goes to the next multiple of so many characters.</summary>
        private const int TabWidth = 8;

        /// <summary>Flattened text with one placeholder char per atomic box.</summary>
        private readonly StringBuilder text = new();

        /// <summary>Items in flatten order.</summary>
        private readonly List<InlineItem> items = [];

        /// <summary>Word state for capitalize across box borders.</summary>
        private readonly TextCase cases = new();
        private bool lastIsCollapsedSpace;
        private bool atStartOfLine = true;
        private int segmentStart;
        private int lineStart;

        /// <summary>Flattened text so far.</summary>
        public string Text => text.ToString();

        /// <summary>Items so far.</summary>
        public InlineItem[] ToArray() => items.ToArray();

        /// <summary>Records an open/close/out-of-flow marker at the current text position.</summary>
        public void AddMarker(InlineItemKind kind, LayoutBox box) =>
            items.Add(new InlineItem(kind, box, text.Length));

        /// <summary>Adds an atomic box with its placeholder character.</summary>
        public void AddAtomic(LayoutBox box)
        {
            text.Append(InlineContent.AtomicChar);
            items.Add(new InlineItem(InlineItemKind.Atomic, box, text.Length - 1, 1));
            lastIsCollapsedSpace = false;
            atStartOfLine = false;
            cases.EndWord();
        }

        /// <summary>Forced line break (from &lt;br&gt; or a preserved newline).</summary>
        public void AddBreak(LayoutBox box)
        {
            items.Add(new InlineItem(InlineItemKind.Break, box, text.Length));
            ResetLine();
        }

        /// <summary>Appends one text box's characters under its white-space and transform rules.</summary>
        public void AppendText(LayoutBox box)
        {
            string source = box.Text ?? "";
            WhiteSpace whiteSpace = box.Style.WhiteSpace;
            TextTransform transform = box.Style.TextTransform;
            segmentStart = text.Length;
            bool preserved = whiteSpace is WhiteSpace.Pre or WhiteSpace.PreWrap;
            bool breaks = preserved || whiteSpace == WhiteSpace.PreLine;
            for (int i = 0; i < source.Length; i++)
            {
                char c = source[i];
                if (breaks && IsLineBreak(c))
                {
                    if (c == '\r' && i + 1 < source.Length && source[i + 1] == '\n') i++;
                    AppendLineBreak(box, whiteSpace);
                }
                else if (preserved) AppendPreserved(c, transform);
                else if (IsSpace(c)) AppendCollapsedSpace(transform);
                else AppendCharacter(c, transform);
            }
            FlushSegment(box);
        }

        /// <summary>Closes the segment and emits a break for a preserved newline.</summary>
        private void AppendLineBreak(LayoutBox box, WhiteSpace whiteSpace)
        {
            if (whiteSpace == WhiteSpace.PreLine) TrimCollapsedSpace();
            FlushSegment(box);
            AddBreak(box);
            segmentStart = text.Length;
        }

        /// <summary>Preserved character; tabs expand to the next multiple of 8.</summary>
        private void AppendPreserved(char c, TextTransform transform)
        {
            if (c != '\t')
            {
                AppendCharacter(c, transform);
                return;
            }
            do AppendCharacter(' ', transform);
            while ((text.Length - lineStart) % TabWidth != 0);
        }

        /// <summary>One real character through the case transformer.</summary>
        private void AppendCharacter(char c, TextTransform transform)
        {
            text.Append(cases.Next(c, transform));
            lastIsCollapsedSpace = false;
            atStartOfLine = false;
        }

        /// <summary>One collapsed space, dropped at line start and after another.</summary>
        private void AppendCollapsedSpace(TextTransform transform)
        {
            if (atStartOfLine || lastIsCollapsedSpace) return;
            text.Append(cases.Next(' ', transform));
            lastIsCollapsedSpace = true;
            atStartOfLine = false;
        }

        /// <summary>Turns the characters since the segment start into one text item.</summary>
        private void FlushSegment(LayoutBox box)
        {
            int length = text.Length - segmentStart;
            if (length > 0) items.Add(new InlineItem(InlineItemKind.Text, box, segmentStart, length));
        }

        /// <summary>Removes a trailing collapsed space before a pre-line break, adjusting item ranges.</summary>
        private void TrimCollapsedSpace()
        {
            if (!lastIsCollapsedSpace) return;
            int removed = text.Length - 1;
            text.Length = removed;
            lastIsCollapsedSpace = false;
            for (int i = items.Count - 1; i >= 0; i--)
            {
                InlineItem item = items[i];
                if (item.Start > removed)
                {
                    items[i] = item with { Start = item.Start - 1 };
                    continue;
                }
                if (item.Kind == InlineItemKind.Text && removed < item.End)
                {
                    if (item.Length == 1) items.RemoveAt(i);
                    else items[i] = item with { Length = item.Length - 1 };
                }
                return;
            }
        }

        /// <summary>Starts a fresh line for whitespace collapsing purposes.</summary>
        private void ResetLine()
        {
            lastIsCollapsedSpace = false;
            atStartOfLine = true;
            lineStart = text.Length;
            cases.EndWord();
        }

        private static bool IsSpace(char c) => c is ' ' or '\t' or '\n' or '\r' or '\f';

        private static bool IsLineBreak(char c) => c is '\n' or '\r';
    }
}
