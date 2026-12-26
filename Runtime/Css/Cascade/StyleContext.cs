#nullable enable
namespace HtmlUi.Css;

/// <summary>Everything outside the matching rules that the style of an element depends on.</summary>
internal readonly record struct StyleContext(
    RuleIndex Rules,
    DeclarationBlock? StyleAttribute,
    double? Fraction,
    StyleSlot? Parent,
    int ParentVersion,
    bool IsParentRendered,
    float RootFontSize);
