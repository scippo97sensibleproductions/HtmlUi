#nullable enable
namespace HtmlUi.Unity;

/// <summary>Where text fields copy to and paste from.</summary>
public interface IHtmlUiClipboard
{
    string Text { get; set; }
}
