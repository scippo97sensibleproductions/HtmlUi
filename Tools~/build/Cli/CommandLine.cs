using System;
using System.Globalization;

namespace HtmlUi.Cli;

/// <summary>The arguments of one htmlui call.</summary>
internal sealed class CommandLine
{
    public const int UsageExitCode = 64;

    /// <summary>Shown when the arguments make no sense.</summary>
    public const string UsageText = """
        Usage: htmlui render <page.html> -o out.png [--size 1920x1080] [--time 0.5] [--input "right submit"] [--language it.txt] [--root folder]
               htmlui check <page.html> [--strict] [--root folder]
               htmlui texts <folder> -o <language.txt> [--code folder]
               htmlui reference -o <file.md>

        texts collects what players read into a translation file; --code adds the texts in T("...") and N("...") calls of C# files.

        --input plays steps before the picture is taken:
          left right up down submit cancel   keys or gamepad
          hover:X,Y click:X,Y                pointer, in px of the picture
          press:X,Y release                  the same in two steps, to drag
          type:some_text key:Backspace       writes in the text field; _ is a space
          wheel:N                            scrolls N px down at the pointer
          wait:SECONDS                       lets animations run
        """;

    private const int MaxDimension = 10000;

    /// <summary>render, check, texts or reference.</summary>
    public string Command { get; private set; } = "";

    /// <summary>Page (or folder for texts) argument.</summary>
    public string Page { get; private set; } = "";

    /// <summary>Output file for render/reference/texts (-o).</summary>
    public string OutputPath { get; private set; } = "";

    /// <summary>Render width in px (default 1920).</summary>
    public int Width { get; private set; } = 1920;

    /// <summary>Render height in px (default 1080).</summary>
    public int Height { get; private set; } = 1080;

    /// <summary>Seconds to let the page run before rendering.</summary>
    public double Time { get; private set; }

    /// <summary>Input steps played before the render.</summary>
    public InputScript Input { get; private set; } = InputScript.Empty;

    /// <summary>Folder that '/'-rooted paths resolve against.</summary>
    public string Root { get; private set; } = "";

    /// <summary>C# folder scanned for translatable strings (texts command).</summary>
    public string Code { get; private set; } = "";

    /// <summary>Translation file to render with.</summary>
    public string Language { get; private set; } = "";

    /// <summary>check: warnings count as errors.</summary>
    public bool Strict { get; private set; }

    /// <summary>False when something is unknown, missing or malformed.</summary>
    public static bool TryParse(string[] args, out CommandLine line)
    {
        line = new CommandLine();
        if (args is not ["render" or "check" or "texts" or "reference", ..]) return false;
        line.Command = args[0];
        for (int i = 1; i < args.Length; i++)
        {
            string argument = args[i];
            if (argument == "--strict" && line.Command == "check") line.Strict = true;
            else if (argument.StartsWith('-'))
            {
                if (++i >= args.Length || !line.TrySetOption(argument, args[i])) return false;
            }
            else if (line.Page.Length == 0) line.Page = argument;
            else return false;
        }
        if (line.Command == "reference") return line.OutputPath.Length > 0;
        return line.Page.Length > 0 && (line.Command == "check" || line.OutputPath.Length > 0);
    }

    /// <summary>Applies one --option value, command-specific options rejected elsewhere.</summary>
    private bool TrySetOption(string option, string value)
    {
        if (option == "--root")
        {
            Root = value;
            return true;
        }
        if (option == "-o" && Command is "render" or "reference" or "texts")
        {
            OutputPath = value;
            return true;
        }
        if (option == "--code" && Command == "texts")
        {
            Code = value;
            return true;
        }
        if (Command != "render") return false;
        switch (option)
        {
            case "-o":
                OutputPath = value;
                return true;
            case "--language":
                Language = value;
                return true;
            case "--size":
                return TrySetSize(value);
            case "--time":
                if (!double.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out double time)) return false;
                Time = time;
                return true;
            case "--input":
                if (!InputScript.TryParse(value, out var input)) return false;
                Input = input;
                return true;
            default:
                return false;
        }
    }

    /// <summary>Parses "WxH" into Width/Height.</summary>
    private bool TrySetSize(string value)
    {
        if (value.Split('x') is not [var w, var h] || !TryParseDimension(w, out int width) || !TryParseDimension(h, out int height)) return false;
        (Width, Height) = (width, height);
        return true;
    }

    /// <summary>Positive integer up to the dimension cap.</summary>
    private static bool TryParseDimension(string text, out int size)
        => int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out size) && size is > 0 and <= MaxDimension;
}
