#nullable enable
using System;
using System.Collections.Generic;

namespace HtmlUi.Layout;

/// <summary>Cuts the inline content into the parts between line-break opportunities, so a line never ends inside a part.</summary>
internal static class UnitSplitter
{
    /// <summary>The units in order; empty when the content takes no line at all.</summary>
    public static List<InlineUnit> Split(InlineContent content, bool[] breaks, InlineWidths widths)
    {
        return new Cut(content, breaks, widths).Run();
    }

    /// <summary>Walks the items once, holding the unit under construction; the pending Opens belong to it only until a break moves them.</summary>
    private sealed class Cut
    {
        private readonly InlineContent content;
        private readonly bool[] breaks;
        private readonly InlineWidths widths;
        private readonly List<InlineUnit> units = [];
        /// <summary>Start of the unit under construction.</summary>
        private InlinePosition start = new(0, 0);

        /// <summary>Width accumulated for the current unit.</summary>
        private float width;

        /// <summary>End of the last character seen, for trailing-space widths.</summary>
        private int lastCharEnd;

        /// <summary>First character of the current trailing-space run, or -1.</summary>
        private int trailingFrom = -1;

        /// <summary>Whether the current unit holds any character.</summary>
        private bool hasChars;

        /// <summary>Whether the current unit holds any inline-box edge.</summary>
        private bool hasEdge;

        /// <summary>First Open item not yet absorbed into a unit, or -1.</summary>
        private int pendingOpen = -1;

        /// <summary>Edge width of the pending opens.</summary>
        private float pendingWidth;

        /// <summary>Creates a cutter over one content stream.</summary>
        internal Cut(InlineContent content, bool[] breaks, InlineWidths widths)
        {
            this.content = content;
            this.breaks = breaks;
            this.widths = widths;
        }

        /// <summary>Walks every item once and returns the units.</summary>
        internal List<InlineUnit> Run()
        {
            var items = content.Items;
            for (int i = 0; i < items.Length; i++)
            {
                switch (items[i].Kind)
                {
                    case InlineItemKind.Text: WalkText(i); break;
                    case InlineItemKind.Atomic: WalkAtomic(i); break;
                    case InlineItemKind.Open: WalkOpen(i); break;
                    case InlineItemKind.Close: WalkClose(i); break;
                    case InlineItemKind.Break: WalkBreak(i); break;
                }
            }
            Finish();
            return units;
        }

        /// <summary>Consumes a text item, ending the unit at each break opportunity.</summary>
        private void WalkText(int index)
        {
            var item = content.Items[index];
            string text = content.Text;
            int from = Math.Clamp(item.Start, 0, text.Length);
            int to = Math.Clamp(item.End, from, text.Length);
            int runFrom = from;
            for (int c = from; c < to; c++)
            {
                if (hasChars && IsBreak(c))
                {
                    EndSoft(index, c, widths.Of(runFrom, c));
                    runFrom = c;
                }
                AbsorbPending();
                hasChars = true;
                if (text[c] == ' ')
                {
                    if (trailingFrom < 0) trailingFrom = c;
                }
                else trailingFrom = -1;
                lastCharEnd = c + 1;
            }
            width += widths.Of(runFrom, to);
        }

        /// <summary>Consumes an atomic box as one unbreakable character.</summary>
        private void WalkAtomic(int index)
        {
            var item = content.Items[index];
            if (hasChars && IsBreak(item.Start)) EndSoft(index, item.Start, 0f);
            AbsorbPending();
            int from = Math.Clamp(item.Start, 0, content.Text.Length);
            int to = Math.Clamp(item.End, from, content.Text.Length);
            width += widths.Of(from, to);
            hasChars = true;
            trailingFrom = -1;
            lastCharEnd = to;
        }

        /// <summary>Counts an opening edge; it stays pending until the next character.</summary>
        private void WalkOpen(int index)
        {
            float edge = EdgeOf(content.Items[index]);
            width += edge;
            if (edge != 0f) hasEdge = true;
            if (pendingOpen < 0)
            {
                pendingOpen = index;
                pendingWidth = edge;
            }
            else pendingWidth += edge;
        }

        /// <summary>Counts a closing edge into the current unit.</summary>
        private void WalkClose(int index)
        {
            float edge = EdgeOf(content.Items[index]);
            width += edge;
            if (edge != 0f) hasEdge = true;
            if (pendingOpen >= 0) pendingWidth += edge;
        }

        /// <summary>A forced break ends the unit behind itself, with everything before it on this line.</summary>
        private void WalkBreak(int index)
        {
            AbsorbPending();
            Emit(new InlinePosition(index + 1, ItemChar(index + 1)), width, TrailingWidth(), true);
            width = 0f;
            trailingFrom = -1;
        }

        /// <summary>Ends the unit at a soft break, carrying pending opens to the next unit.</summary>
        private void EndSoft(int index, int charAt, float runWidth)
        {
            int boundary = pendingOpen >= 0 ? pendingOpen : index;
            int boundaryChar = boundary == index ? charAt : ItemChar(boundary);
            float carry = pendingWidth;
            AbsorbPending();
            float endWidth = width + runWidth - carry;
            Emit(new InlinePosition(boundary, boundaryChar), endWidth, TrailingWidth(), false);
            width = carry;
            trailingFrom = -1;
            lastCharEnd = boundaryChar;
        }

        /// <summary>Appends the finished unit and starts the next one.</summary>
        private void Emit(InlinePosition end, float unitWidth, float unitTrailing, bool forced)
        {
            units.Add(new InlineUnit(start, end, unitWidth, unitTrailing, forced));
            start = end;
            hasChars = false;
            hasEdge = false;
        }

        /// <summary>Emits (or extends) the final unit at end of content.</summary>
        private void Finish()
        {
            var end = new InlinePosition(content.Items.Length, content.Text.Length);
            if (hasChars || hasEdge)
            {
                Emit(end, width, TrailingWidth(), false);
            }
            else if (units.Count > 0 && units[units.Count - 1].End != end)
            {
                var last = units[units.Count - 1];
                units[units.Count - 1] = last with { End = end, Width = last.Width + width };
            }
            AbsorbPending();
        }

        private float TrailingWidth() => trailingFrom >= 0 ? widths.Of(trailingFrom, lastCharEnd) : 0f;

        /// <summary>Settles pending opens into the current unit.</summary>
        private void AbsorbPending()
        {
            pendingOpen = -1;
            pendingWidth = 0f;
        }

        private bool IsBreak(int c) => c >= 0 && c < breaks.Length && breaks[c];

        /// <summary>Character position where an item starts (end of text past the last item).</summary>
        private int ItemChar(int index)
        {
            if (index >= content.Items.Length) return content.Text.Length;
            return Math.Clamp(content.Items[index].Start, 0, content.Text.Length);
        }

        /// <summary>Sanitized edge width of an open/close item.</summary>
        private static float EdgeOf(InlineItem item)
            => BoxSizer.Finite(InlineWidths.Edge(item));
    }
}
