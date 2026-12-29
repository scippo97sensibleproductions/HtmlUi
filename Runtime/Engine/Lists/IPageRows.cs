#nullable enable
namespace HtmlUi.Engine;

/// <summary>A list that shows only some of its rows and has to choose them again when the page scrolls or changes.</summary>
internal interface IPageRows
{
    /// <summary>
    /// Builds the rows that are needed at the present scroll position. True when it built or removed something, so that
    /// styles and layout are old. Say whether the boxes are those of the present document, because only then can they be checked.
    /// </summary>
    bool Follow(bool isLaidOut);

    /// <summary>Builds the rows that the next arrow or Tab key can lead to. True when it built something.</summary>
    bool PrepareStep();
}
