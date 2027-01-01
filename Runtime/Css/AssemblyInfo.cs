using System.Runtime.CompilerServices;

// Internal value parsers are exercised directly by the NUnit suite through this friend assembly.
[assembly: InternalsVisibleTo("HtmlUi.Tests")]
[assembly: InternalsVisibleTo("HtmlUi.Cli")]
[assembly: InternalsVisibleTo("HtmlUi.Lsp")]
[assembly: InternalsVisibleTo("HtmlUi.Layout")]
