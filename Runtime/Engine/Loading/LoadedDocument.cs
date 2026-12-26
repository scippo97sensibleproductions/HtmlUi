#nullable enable
using System.Collections.Generic;
using HtmlUi.Css;
using HtmlUi.Dom;

namespace HtmlUi.Engine;

/// <summary>A parsed page with its stylesheets in the order in which they apply.</summary>
internal sealed record LoadedDocument(Document Document, IReadOnlyList<Stylesheet> Stylesheets);
