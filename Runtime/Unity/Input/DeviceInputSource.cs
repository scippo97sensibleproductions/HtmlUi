#nullable enable
using UnityEngine;
using UnityEngine.InputSystem;

namespace HtmlUi.Unity;

/// <summary>Default input from raw devices so pages work without any Input Actions asset.</summary>
public sealed class DeviceInputSource : IHtmlUiInputSource
{
    private const float NavigateDeadZone = 0.5f;
    private const float RawWheelThreshold = 20f;
    private const float RawWheelToNotches = 120f;

    /// <summary>Creates a device-backed source with no state.</summary>
    public DeviceInputSource() { }

    /// <summary>Pointer position in screen pixels (bottom-left origin), from the primary pointer.</summary>
    public Vector2 PointerPosition => Pointer.current != null ? Pointer.current.position.ReadValue() : Vector2.zero;

    /// <summary>False without a pointer device, and while a game has locked the cursor to look around with the mouse.</summary>
    public bool PointerPresent => Pointer.current != null && Cursor.lockState != CursorLockMode.Locked;

    /// <summary>Button 0 is the primary press; 1 right, 2 middle on the mouse.</summary>
    public bool PointerPressed(int button)
    {
        var pointer = Pointer.current;
        var mouse = Mouse.current;
        return button switch
        {
            0 => pointer != null && pointer.press.wasPressedThisFrame,
            1 => mouse != null && mouse.rightButton.wasPressedThisFrame,
            2 => mouse != null && mouse.middleButton.wasPressedThisFrame,
            _ => false,
        };
    }

    /// <summary>Button 0 is the primary press; 1 right, 2 middle on the mouse.</summary>
    public bool PointerReleased(int button)
    {
        var pointer = Pointer.current;
        var mouse = Mouse.current;
        return button switch
        {
            0 => pointer != null && pointer.press.wasReleasedThisFrame,
            1 => mouse != null && mouse.rightButton.wasReleasedThisFrame,
            2 => mouse != null && mouse.middleButton.wasReleasedThisFrame,
            _ => false,
        };
    }

    /// <summary>Scroll in wheel notches; raw counts of 20 or more per axis are divided by 120.</summary>
    public Vector2 Scroll
    {
        get
        {
            if (Mouse.current == null) return Vector2.zero;
            Vector2 raw = Mouse.current.scroll.ReadValue();
            return new Vector2(ToNotches(raw.x), ToNotches(raw.y));
        }
    }

    /// <summary>Arrows, WASD, d-pad and left stick merged; strongest axis wins.</summary>
    public Vector2 Navigate
    {
        get
        {
            Vector2 v = Vector2.zero;
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.upArrowKey.isPressed || keyboard.wKey.isPressed) v.y += 1f;
                if (keyboard.downArrowKey.isPressed || keyboard.sKey.isPressed) v.y -= 1f;
                if (keyboard.leftArrowKey.isPressed || keyboard.aKey.isPressed) v.x -= 1f;
                if (keyboard.rightArrowKey.isPressed || keyboard.dKey.isPressed) v.x += 1f;
            }
            var gamepad = Gamepad.current;
            if (gamepad != null)
            {
                v += gamepad.leftStick.ReadValue();
                v += gamepad.dpad.ReadValue();
            }
            if (v.sqrMagnitude > 1f) v = v.normalized;
            if (Mathf.Abs(v.x) < NavigateDeadZone) v.x = 0f;
            if (Mathf.Abs(v.y) < NavigateDeadZone) v.y = 0f;
            return v;
        }
    }

    /// <summary>Enter, space or gamepad south button.</summary>
    public bool SubmitPressed
    {
        get
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame)) return true;
            var gamepad = Gamepad.current;
            return gamepad != null && gamepad.buttonSouth.wasPressedThisFrame;
        }
    }

    /// <summary>Escape or gamepad east button.</summary>
    public bool CancelPressed
    {
        get
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) return true;
            var gamepad = Gamepad.current;
            return gamepad != null && gamepad.buttonEast.wasPressedThisFrame;
        }
    }

    /// <summary>The G key or gamepad west button (X on an Xbox pad).</summary>
    public bool GrabPressed
    {
        get
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.gKey.wasPressedThisFrame) return true;
            var gamepad = Gamepad.current;
            return gamepad != null && gamepad.buttonWest.wasPressedThisFrame;
        }
    }

    /// <summary>Tab.</summary>
    public bool NextPressed => IsTabPressed(withShift: false);

    /// <summary>Shift and Tab.</summary>
    public bool PreviousPressed => IsTabPressed(withShift: true);

    /// <summary>Tab this frame with exactly the requested shift state.</summary>
    private static bool IsTabPressed(bool withShift)
        => Keyboard.current is { } keyboard && keyboard.tabKey.wasPressedThisFrame && keyboard.shiftKey.isPressed == withShift;

    /// <summary>Raw wheel counts above the threshold read as device notches.</summary>
    private static float ToNotches(float raw)
    {
        if (Mathf.Abs(raw) >= RawWheelThreshold) return raw / RawWheelToNotches;
        return raw;
    }
}
