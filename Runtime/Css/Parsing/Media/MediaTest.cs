#nullable enable
namespace HtmlUi.Css;

/// <summary>Tells whether a feature holds in an environment.</summary>
internal delegate bool MediaTest(in MediaEnvironment environment, in MediaFeature feature);
