#nullable enable
using System.Text;

namespace HtmlUi.Benchmarks;

/// <summary>Synthetic pages at several sizes so scaling (linear vs quadratic) is visible in the numbers.</summary>
internal static class Pages
{
    /// <summary>A document with N elements, mixed inline/block/flex, gradients and shadows.</summary>
    public static string Page(int elements)
    {
        var sb = new StringBuilder(elements * 64);
        sb.Append("<!doctype html><html><head><meta name='viewport' content='width=1920,height=1080'><style>");
        sb.Append("body{margin:0;font-family:sans-serif}.card{display:flex;gap:8px;padding:12px;border:1px solid #888;border-radius:12px;background:linear-gradient(180deg,#334,#112);box-shadow:0 4px 12px #0008}.tick{color:#3f3}.bar{width:40%;height:10px;background:#3fd0c9}button{padding:8px 16px}");
        for (int i = 0; i < elements / 20; i++) sb.Append(".c").Append(i).Append("{color:#").Append(i % 10).Append("9f}");
        sb.Append("</style></head><body>");
        for (int i = 0; i < elements; i++)
        {
            sb.Append("<div class='card c").Append(i % (elements / 20 + 1)).Append("'><span class='tick'>").Append(i).Append("</span><div class='bar'></div><button id='b").Append(i).Append("'>Go</button></div>");
        }
        sb.Append("</body></html>");
        return sb.ToString();
    }

    /// <summary>Deep nesting (depth stress for tree walks and layout).</summary>
    public static string Deep(int depth)
    {
        var sb = new StringBuilder(depth * 24);
        sb.Append("<!doctype html><html><body>");
        for (int i = 0; i < depth; i++) sb.Append("<div>");
        sb.Append("leaf");
        for (int i = 0; i < depth; i++) sb.Append("</div>");
        sb.Append("</body></html>");
        return sb.ToString();
    }

    /// <summary>Wide sibling list (sibling/HasSelector stress).</summary>
    public static string Wide(int siblings)
    {
        var sb = new StringBuilder(siblings * 32);
        sb.Append("<!doctype html><html><head><style>.x{padding:4px}.x + .x{margin-top:2px}</style></head><body>");
        for (int i = 0; i < siblings; i++) sb.Append("<div class='x'>item ").Append(i).Append("</div>");
        sb.Append("</body></html>");
        return sb.ToString();
    }

    /// <summary>Text-heavy page (shaping + line breaking).</summary>
    public static string TextHeavy(int paragraphs)
    {
        const string sentence = "The quick brown fox jumps over the lazy dog 0123456789. ";
        var sb = new StringBuilder(paragraphs * 512);
        sb.Append("<!doctype html><html><head><style>p{max-width:800px;line-height:1.4}</style></head><body>");
        for (int i = 0; i < paragraphs; i++)
        {
            sb.Append("<p>");
            for (int s = 0; s < 8; s++) sb.Append(sentence);
            sb.Append("</p>");
        }
        sb.Append("</body></html>");
        return sb.ToString();
    }
}
