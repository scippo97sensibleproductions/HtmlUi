#nullable enable
using System.Net;

namespace HtmlUi.Dom;

/// <summary>Decodes entities such as &amp;amp; and &amp;#169; in texts and attribute values; what is no entity stays as written.</summary>
internal static class HtmlEntities
{
    internal static string Decode(string input) => WebUtility.HtmlDecode(input) ?? "";
}
