#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using HtmlUi.Engine;

namespace HtmlUi.Cli;

/// <summary>A sequence of input steps, to see a page the way a player would after using it.</summary>
internal sealed class InputScript
{
    /// <summary>One step: act on the page, optionally advancing its clock.</summary>
    private delegate void Step(UiPage page, ref double time);

    private readonly List<Step> steps = [];

    /// <summary>The script with no steps.</summary>
    public static InputScript Empty { get; } = new();

    /// <summary>Reads steps separated by spaces, such as "right click:900,500 type:Rusty_Van key:left". An underscore types a space.</summary>
    public static bool TryParse(string text, out InputScript script)
    {
        script = new InputScript();
        foreach (string word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (Parse(word) is not { } step) return false;
            script.steps.Add(step);
        }
        return true;
    }

    /// <summary>Plays all steps and updates the page after each one, as a frame loop does.</summary>
    public void Play(UiPage page, ref double time)
    {
        foreach (var step in steps)
        {
            step(page, ref time);
            page.Update(time);
        }
    }

    /// <summary>Compiles one word into a step, or null when it is not a known step.</summary>
    private static Step? Parse(string word)
    {
        string[] parts = word.Split(':', 2);
        if (parts is ["type", var typed]) return (UiPage page, ref double _) => page.TypeText(typed.Replace('_', ' '));
        if (parts is ["key", var name]) return Enum.TryParse(name, ignoreCase: true, out EditKey key) ? (UiPage page, ref double _) => page.PressEditKey(key) : null;
        float[]? numbers = parts.Length == 2 ? ParseNumbers(parts[1]) : [];
        if (numbers == null) return null;
        return (parts[0], numbers) switch
        {
            ("left", []) => (UiPage page, ref double _) => page.Navigate(NavDirection.Left),
            ("right", []) => (UiPage page, ref double _) => page.Navigate(NavDirection.Right),
            ("up", []) => (UiPage page, ref double _) => page.Navigate(NavDirection.Up),
            ("down", []) => (UiPage page, ref double _) => page.Navigate(NavDirection.Down),
            ("submit", []) => (UiPage page, ref double _) => page.Submit(),
            ("grab", []) => (UiPage page, ref double _) => page.Grab(),
            ("cancel", []) => (UiPage page, ref double _) => page.Cancel(),
            ("hover", [var x, var y]) when float.IsFinite(x) && float.IsFinite(y) => (UiPage page, ref double _) => page.PointerMove(x, y),
            ("drag", [var x, var y, var toX, var toY]) when float.IsFinite(x) && float.IsFinite(y) && float.IsFinite(toX) && float.IsFinite(toY) => (UiPage page, ref double _) => Drag(page, x, y, toX, toY),
            ("press", [var x, var y]) when float.IsFinite(x) && float.IsFinite(y) => (UiPage page, ref double _) => Press(page, x, y),
            ("release", []) => (UiPage page, ref double _) => page.PointerUp(0),
            ("click", [var x, var y]) when float.IsFinite(x) && float.IsFinite(y) => (UiPage page, ref double _) => Click(page, x, y),
            ("wheel", [var distance]) when float.IsFinite(distance) => (UiPage page, ref double _) => page.Wheel(0f, distance),
            ("wait", [var seconds]) when float.IsFinite(seconds) && seconds >= 0f => (UiPage _, ref double time) => time += seconds,
            _ => null,
        };
    }

    /// <summary>Moves to a point and presses the primary button.</summary>
    private static void Press(UiPage page, float x, float y)
    {
        page.PointerMove(x, y);
        page.PointerDown(0);
    }

    /// <summary>Drags from one point to another and holds there; "release" drops.</summary>
    private static void Drag(UiPage page, float x, float y, float toX, float toY)
    {
        Press(page, x, y);
        page.PointerMove(toX, toY);
    }

    /// <summary>Press plus release at a point.</summary>
    private static void Click(UiPage page, float x, float y)
    {
        Press(page, x, y);
        page.PointerUp(0);
    }

    /// <summary>Null when one of them is no number, which matches no step.</summary>
    private static float[]? ParseNumbers(string text)
    {
        string[] words = text.Split(',');
        var numbers = new float[words.Length];
        for (int i = 0; i < words.Length; i++)
            if (!float.TryParse(words[i], NumberStyles.Float, CultureInfo.InvariantCulture, out numbers[i])) return null;
        return numbers;
    }
}