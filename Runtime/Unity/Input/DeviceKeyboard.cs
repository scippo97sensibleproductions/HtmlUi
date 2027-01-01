#nullable enable
using System.Text;
using HtmlUi.Engine;
using UnityEngine.InputSystem;

namespace HtmlUi.Unity;

/// <summary>Typing on the keyboard of the computer.</summary>
internal sealed class DeviceKeyboard : IHtmlUiKeyboard
{
    /// <summary>Characters typed since the last Read.</summary>
    private readonly StringBuilder typed = new();
    private Keyboard? listening;

    /// <summary>Follows the keyboard that is in use, which can change at any time.</summary>
    public void Start() => Listen(Keyboard.current);

    /// <summary>Stops listening.</summary>
    public void Halt() => Listen(null);

    /// <summary>One frame: typed text, held/clamped edit key, modifiers and shortcut command.</summary>
    public KeyboardFrame Read()
    {
        if (listening is not { } keyboard) return default;
        string text = typed.ToString();
        typed.Clear();
        bool isShortcut = keyboard.ctrlKey.isPressed && !keyboard.altKey.isPressed || keyboard.leftCommandKey.isPressed || keyboard.rightCommandKey.isPressed;
        return new KeyboardFrame(text, HeldEditKey(keyboard), keyboard.shiftKey.isPressed, isShortcut,
            isShortcut ? PressedCommand(keyboard) : EditCommand.None, keyboard.anyKey.isPressed && !IsPageKeyHeld(keyboard));
    }

    /// <summary>Switches the listened keyboard, dropping buffered text.</summary>
    private void Listen(Keyboard? keyboard)
    {
        if (listening == keyboard) return;
        if (listening != null) listening.onTextInput -= OnTextInput;
        if (keyboard != null) keyboard.onTextInput += OnTextInput;
        listening = keyboard;
        typed.Clear();
    }

    /// <summary>With Ctrl held, some keyboards send control characters; the field ignores those itself.</summary>
    private void OnTextInput(char character) => typed.Append(character);

    /// <summary>Ctrl/Cmd shortcuts pressed this frame (layout-aware letter lookup).</summary>
    private static EditCommand PressedCommand(Keyboard keyboard)
    {
        if (WasTyped(keyboard, "a")) return EditCommand.SelectAll;
        if (WasTyped(keyboard, "c")) return EditCommand.Copy;
        if (WasTyped(keyboard, "x")) return EditCommand.Cut;
        if (WasTyped(keyboard, "z")) return EditCommand.Undo;
        if (WasTyped(keyboard, "y")) return EditCommand.Redo;
        return WasTyped(keyboard, "v") ? EditCommand.Paste : EditCommand.None;
    }

    /// <summary>Finds a letter by what is printed on the key, for keyboards that are not QWERTY.</summary>
    private static bool WasTyped(Keyboard keyboard, string letter) => keyboard.FindKeyOnCurrentKeyboardLayout(letter) is { wasPressedThisFrame: true };

    /// <summary>Held editing key; the most recently pressed wins when several are held at once.</summary>
    private static EditKey? HeldEditKey(Keyboard keyboard)
    {
        if (keyboard.backspaceKey.wasPressedThisFrame) return EditKey.Backspace;
        if (keyboard.deleteKey.wasPressedThisFrame) return EditKey.Delete;
        if (keyboard.leftArrowKey.wasPressedThisFrame) return EditKey.Left;
        if (keyboard.rightArrowKey.wasPressedThisFrame) return EditKey.Right;
        if (keyboard.homeKey.wasPressedThisFrame) return EditKey.Home;
        if (keyboard.endKey.wasPressedThisFrame) return EditKey.End;
        if (keyboard.backspaceKey.isPressed) return EditKey.Backspace;
        if (keyboard.deleteKey.isPressed) return EditKey.Delete;
        if (keyboard.leftArrowKey.isPressed) return EditKey.Left;
        if (keyboard.rightArrowKey.isPressed) return EditKey.Right;
        if (keyboard.homeKey.isPressed) return EditKey.Home;
        return keyboard.endKey.isPressed ? EditKey.End : null;
    }

    /// <summary>True for keys the page itself consumes (Tab/Enter/Escape/arrows), so they are not "any key".</summary>
    private static bool IsPageKeyHeld(Keyboard keyboard)
        => keyboard.tabKey.isPressed || keyboard.enterKey.isPressed || keyboard.numpadEnterKey.isPressed || keyboard.escapeKey.isPressed
            || keyboard.upArrowKey.isPressed || keyboard.downArrowKey.isPressed;
}
