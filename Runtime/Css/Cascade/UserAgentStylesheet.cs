#nullable enable
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>The browser-style defaults for the tags in section 6, written as an ordinary stylesheet.</summary>
internal static class UserAgentStylesheet
{
    public const string Text = """
        /* Hidden until shown: head content, [hidden], closed dialogs. */
        head, title, meta, link, style, script, template, [hidden], dialog:not([open]) {
            display: none;
        }

        /* Block containers and flow content. */
        html, body, div, p, h1, h2, h3, h4, h5, h6, ul, ol, section, header, footer, main, nav, article, aside, hr, dialog, form, li, details, summary {
            display: block;
        }

        /* Page defaults; an 8px body margin leaves room for content. */
        body { margin: 8px; }
        p { margin: 1em 0; }

        /* Headings grow down in size while the vertical margin shrinks. */
        h1 { font-size: 2em; margin: 0.67em 0; font-weight: bold; }
        h2 { font-size: 1.5em; margin: 0.83em 0; font-weight: bold; }
        h3 { font-size: 1.17em; margin: 1em 0; font-weight: bold; }
        h4 { font-size: 1em; margin: 1.33em 0; font-weight: bold; }
        h5 { font-size: 0.83em; margin: 1.67em 0; font-weight: bold; }
        h6 { font-size: 0.67em; margin: 2.33em 0; font-weight: bold; }

        /* Lists indent from the left; nested lists stay tight. */
        ul, ol { margin: 1em 0; padding-left: 40px; }
        li ul, li ol { margin-top: 0; margin-bottom: 0; }

        /* Inline emphasis and decorations a browser gives without author CSS. */
        b, strong { font-weight: bold; }
        em, i { font-style: italic; }
        u { text-decoration-line: underline; }
        s { text-decoration-line: line-through; }
        small { font-size: 0.8333em; }

        /* Links with a destination are blue, underlined and pointable. */
        a[href] { color: #0000ee; text-decoration-line: underline; cursor: pointer; }

        /* Tables: rows of cells; captions sit on top. */
        table { display: table; border-collapse: separate; border-spacing: 2px; }
        caption { display: table-caption; text-align: center; }
        thead { display: table-header-group; }
        tbody { display: table-row-group; }
        tfoot { display: table-footer-group; }
        tr { display: table-row; }
        td, th { display: table-cell; padding: 1px 2px; }
        th { font-weight: bold; text-align: center; }

        /* A rule separates content with a grey line and breathing room. */
        hr { border: 1px solid #808080; margin: 0.5em auto; color: #808080; }

        /* Buttons keep their own size and centred label; disabled softens. */
        button {
            display: inline-block;
            box-sizing: border-box;
            padding: 1px 6px;
            border: 2px solid #767676;
            background-color: #efefef;
            color: black;
            text-align: center;
            cursor: default;
            font-weight: 400;
            font-size: 13.333px;
            font-family: sans-serif;
            letter-spacing: normal;
            word-spacing: normal;
            text-transform: none;
            line-height: normal;
        }
        button:disabled { color: #a0a0a0; }

        /* Text fields clip overflow; how wide they are without a width is up to the layout. Checkable boxes shrink. */
        input {
            display: inline-block;
            box-sizing: content-box;
            padding: 1px 2px;
            border: 2px solid #767676;
            background-color: white;
            color: black;
            font-weight: 400;
            font-size: 13.333px;
            font-family: sans-serif;
            letter-spacing: normal;
            word-spacing: normal;
            text-transform: none;
            line-height: normal;
            white-space: pre;
            overflow: hidden;
        }
        input[type=checkbox i], input[type=radio i] {
            width: 13px;
            height: 13px;
            margin: 3px;
            padding: 0;
            box-sizing: border-box;
        }
        input[type=radio i] { border-radius: 50%; }
        input[type=checkbox i]:checked, input[type=radio i]:checked { background-color: #0075ff; }
        input[type=hidden i] { display: none; }
        input:placeholder-shown, textarea:placeholder-shown { color: #757575; }
        textarea {
            display: inline-block;
            box-sizing: border-box;
            width: 200px;
            height: 72px;
            margin: 2px;
            padding: 2px 4px;
            border: 1px solid #767676;
            background-color: white;
            color: black;
            font-family: sans-serif;
            font-size: 13.333px;
            white-space: pre-wrap;
            overflow: auto;
        }

        /* --value is where a slider or progress bar stands, from 0 to 1: ::before is the filled part, ::after the thumb. */
        input[type=range i], progress, meter {
            display: inline-block;
            position: relative;
            box-sizing: border-box;
            height: 6px;
            margin: 5px 2px;
            padding: 0;
            border: 0;
            border-radius: 3px;
            background-color: #cccccc;
            overflow: visible;
        }
        progress, meter { width: 160px; }
        input[type=range i]::before, progress::before, meter::before {
            content: "";
            position: absolute;
            left: 0;
            top: 0;
            bottom: 0;
            width: calc(var(--value) * 100%);
            border-radius: inherit;
            background-color: #0075ff;
        }
        input[type=range i]::after {
            content: "";
            position: absolute;
            left: calc(var(--value) * (100% - 16px));
            top: 50%;
            width: 16px;
            height: 16px;
            margin-top: -8px;
            border-radius: 50%;
            background-color: #0075ff;
        }

        /* A closed dropdown is one line of text and an arrow; it is as wide as its widest option. */
        select {
            display: inline-flex;
            align-items: center;
            gap: 6px;
            box-sizing: border-box;
            padding: 1px 6px;
            border: 1px solid #767676;
            background-color: white;
            color: black;
            cursor: default;
            font-weight: 400;
            font-size: 13.333px;
            font-family: sans-serif;
            letter-spacing: normal;
            word-spacing: normal;
            text-transform: none;
            line-height: normal;
            white-space: nowrap;
        }
        select:disabled { color: #a0a0a0; }
        select::picker-icon {
            content: "";
            flex-shrink: 0;
            box-sizing: border-box;
            width: 0.5em;
            height: 0.5em;
            margin: -0.25em 0.1em 0;
            border: solid currentColor;
            border-width: 0 0.12em 0.12em 0;
            transform: rotate(45deg);
        }

        /* The open list lies above the page, below or above its select; margins keep it away from the control. */
        select::picker(select) {
            display: block;
            box-sizing: border-box;
            border: 1px solid #767676;
            background-color: white;
            color: black;
            overflow: auto;
        }
        option { display: block; padding: 1px 6px; white-space: nowrap; cursor: default; }
        option:focus { background-color: #0075ff; color: white; outline-offset: -2px; }
        option:disabled { color: #a0a0a0; }
        optgroup { display: block; font-weight: 700; padding: 1px 6px; white-space: nowrap; cursor: default; }
        optgroup option { padding-left: 18px; }

        /* A closed details shows only its summary; clicking the summary toggles it. */
        details:not([open]) > *:not(summary) { display: none; }
        summary { cursor: pointer; }

        /* Images sit inline and clip; labels wait for their control. */
        img, svg { display: inline-block; overflow: hidden; }
        label { cursor: default; }

        /* An open dialog centres itself and covers the page flow. */
        dialog[open] {
            position: absolute;
            left: 0;
            right: 0;
            margin: auto;
            width: max-content;
            border: 2px solid black;
            padding: 1em;
            background-color: white;
            color: black;
        }

        /* Holds the copy of a dragged element, above everything. */
        drag-image { display: block; position: fixed; left: 0; top: 0; width: 0; height: 0; z-index: 2147483647; pointer-events: none; }

        /* Keyboard focus gets an outline at the lowest possible specificity. */
        :where(:focus-visible) { outline: 2px solid #101010; outline-offset: 0; }
        """;

    /// <summary>The same for every page, so it is read once.</summary>
    public static Stylesheet Sheet { get; } = CssParser.Parse(Text, "default styles", 1, new DiagnosticBag());
}
