#nullable enable
namespace HtmlUi.Unity;

/// <summary>Where the text for input fields comes from. A game can supply a screen keyboard, for example.</summary>
public interface IHtmlUiKeyboard
{
    /// <summary>A text field is being edited from now on; collect what is typed. Also called while already started.</summary>
    void Start();

    /// <summary>No text field is being edited any more.</summary>
    void Halt();

    /// <summary>What happened since the last call. Only called between Start and Stop.</summary>
    KeyboardFrame Read();
}
