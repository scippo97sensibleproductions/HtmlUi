#nullable enable
using HtmlUi.Engine;

namespace HtmlUi.Unity;

/// <summary>What the keyboard did for a text field since the last frame.</summary>
/// <param name="Text">Characters typed, in order.</param>
/// <param name="Held">The caret or delete key held now; repeating it is not the keyboard's job.</param>
/// <param name="Select">Shift is held: caret keys extend the selection.</param>
/// <param name="Word">Ctrl or Command is held: caret keys go word by word.</param>
/// <param name="Command">The shortcut pressed in this frame.</param>
/// <param name="IsFieldKeyHeld">The keys held now belong to the field, so they must not also move the focus or press buttons.</param>
public readonly record struct KeyboardFrame(string Text, EditKey? Held, bool Select, bool Word, EditCommand Command, bool IsFieldKeyHeld);
