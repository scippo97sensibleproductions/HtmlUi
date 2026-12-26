#nullable enable
namespace HtmlUi.Dom;

/// <summary>A leaf text node; layout shapes its Data into a TextFragment.</summary>
public sealed class TextNode : Node
{
    private string data = "";

    internal TextNode(Document owner) : base(owner) { }

    /// <summary>Text content; the same value again changes nothing.</summary>
    public string Data
    {
        get => data;
        set
        {
            string newValue = value ?? "";
            if (Data == newValue) return;
            // Only :empty looks at text, so other text needs no new styles.
            var changes = Data.Length == 0 || newValue.Length == 0 ? DirtyFlags.Structure : DirtyFlags.Layout;
            data = newValue;
            Changed(changes);
        }
    }

    /// <summary>Copies the text; a cloned text node has no children either way.</summary>
    public override Node CloneNode(bool deep)
    {
        var clone = new TextNode(OwnerDocument) { SourceLine = SourceLine };
        clone.data = Data;
        return clone;
    }
}
