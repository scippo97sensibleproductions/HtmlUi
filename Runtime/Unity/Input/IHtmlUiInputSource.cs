#nullable enable
using UnityEngine;

namespace HtmlUi.Unity;

/// <summary>Where pointer and navigation input comes from, so a game can supply its own action map.</summary>
public interface IHtmlUiInputSource
{
    /// <summary>Pointer position in screen pixels (bottom-left origin), or zero when absent.</summary>
    Vector2 PointerPosition { get; }

    /// <summary>True when a pointer device is present this frame.</summary>
    bool PointerPresent { get; }

    /// <summary>True only on the frame the button went down.</summary>
    bool PointerPressed(int button);

    /// <summary>True only on the frame the button went up.</summary>
    bool PointerReleased(int button);

    /// <summary>Scroll delta this frame in wheel units.</summary>
    Vector2 Scroll { get; }

    /// <summary>Directional navigation vector, x right, y up, in -1..1.</summary>
    Vector2 Navigate { get; }

    /// <summary>True only on the frame confirm was pressed.</summary>
    bool SubmitPressed { get; }

    /// <summary>True only on the frame cancel was pressed.</summary>
    bool CancelPressed { get; }

    /// <summary>True only on the frame the key that picks up a draggable was pressed. Optional: without it only the pointer can drag.</summary>
    bool GrabPressed => false;

    /// <summary>True only on the frame the key for the next control was pressed, such as Tab. Optional.</summary>
    bool NextPressed => false;

    /// <summary>True only on the frame the key for the previous control was pressed, such as Shift+Tab. Optional.</summary>
    bool PreviousPressed => false;
}
