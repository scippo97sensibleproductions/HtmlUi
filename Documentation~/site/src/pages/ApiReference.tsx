import * as React from 'react';
import { Braces } from 'lucide-react';
import { Badge } from '@/components/ui/badge';
import { CodeBlock, DataTable, InlineCode, PageHeader, P, Procedure, SectionHeader, WrongRight } from '@/components/docs';
import { Segmented } from '@/components/playground';

type Surface = 'HtmlUiView' | 'UiPage' | 'Element' | 'Events & services';

const SURFACES: Record<Surface, { intro: string; rows: [string, string, string][]; example: string }> = {
  HtmlUiView: {
    intro: 'The one Unity component. Set Page, subscribe to Loaded, drive visibility and language from C#.',
    rows: [
      ['Page : string', 'path under StreamingAssets/ui (or your loader)', 'view.Page = "shop.html"'],
      ['Current : UiPage', 'the loaded page; null before first load', 'UiPage page = view.Current'],
      ['SortingOrder : int', 'higher draws in front; all visible views get input', 'view.SortingOrder = 10'],
      ['Visible : bool', 'off screen but still loaded (menus over gameplay)', 'view.Visible = false'],
      ['InputEnabled : bool', 'visible but inert — set on views behind the front one', 'view.InputEnabled = false'],
      ['Translation : TranslationTable', 'reloads page + raises Loaded; null = page texts', 'view.Translation = table'],
      ['InputSource', 'your IHtmlUiInputSource instead of raw devices', 'view.InputSource = mine'],
      ['Services : HtmlUiServices', 'Loader / Fonts / Keyboard / Clipboard (restarts next frame)', 'new HtmlUiServices { Keyboard = k }'],
      ['RegisterTexture(name, tex, everyFrame)', 'exposes a Texture/RenderTexture/video as runtime:name', 'view.RegisterTexture("minimap", rt, true)'],
      ['Loaded : event', 'after first load AND every hot reload — reconnect here', 'view.Loaded += OnLoaded'],
    ],
    example: `[RequireComponent(typeof(HtmlUiView))]
public sealed class PauseScreen : MonoBehaviour
{
    private HtmlUiView view;
    private void Awake()
    {
        view = GetComponent<HtmlUiView>();
        view.Loaded += OnLoaded;
    }
    private void OnLoaded(HtmlUiView loaded)
    {
        UiPage page = loaded.Current;
        page.Get("resume").OnClick(() => view.Visible = false);
    }
}`,
  },
  UiPage: {
    intro: 'One loaded page: reach elements, manage focus, ask about input state. Positions in are device px; inside, everything is CSS px.',
    rows: [
      ['Get(id) : Element', 'throws with nearest-id suggestion when missing', 'page.Get("health-bar")'],
      ['Document', 'GetElementById (null when missing), QuerySelectorAll', 'page.Document.QuerySelectorAll(".x")'],
      ['AddFromTemplate(tpl, parent)', 'clones a <template> row into a parent; returns it', 'page.AddFromTemplate("row", list)'],
      ['Focus(el) / FocusedElement', 'programmatic focus; FocusChanged event', 'page.Focus(resumeBtn)'],
      ['FocusChanged / HoverChanged / Activated', 'hooks for sounds and UI reactions', 'page.FocusChanged += el => Click();'],
      ['EditedField', 'non-null while a text field is edited — guard game keys', 'if (page.EditedField == null) …'],
      ['ReducedMotion : bool', '@media (prefers-reduced-motion) environment', 'page.ReducedMotion = true'],
      ['Cursor / IsDragging', 'cursor keyword under pointer; drag in progress?', 'if (page.Cursor == "pointer") …'],
      ['Diagnostics', 'every message the page produced, with codes', 'foreach (var d in page.Diagnostics.Items)'],
    ],
    example: `Element row = page.AddFromTemplate("player", list);
row.QuerySelector(".name").TextContent = player.Name; // HtmlUi.Css
row.ClassList.Set("ready", player.IsReady);`,
  },
  Element: {
    intro: 'One part of a page. State lives in attributes; CSS and C# both read it there. Setting the current value again is free.',
    rows: [
      ['TextContent : string (set)', 'plain text — the only safe sink for player text', 'e.TextContent = name'],
      ['InnerHtml : string (set)', 'parses markup — never with player-supplied text', 'list.InnerHtml = "" (clear)'],
      ['ClassList', 'Add / Remove / Set(name, present) / Contains', 'e.ClassList.Set("low", hp < .25f)'],
      ['SetAttribute / GetAttribute / RemoveAttribute', 'value, checked, open, disabled…', 'e.SetAttribute("open", "")'],
      ['ToggleAttribute(name, present)', 'conditional attribute presence', 'e.ToggleAttribute("disabled", busy)'],
      ['Hidden : bool', 'display none equivalent', 'e.Hidden = true'],
      ['QuerySelector(".x")', 'first match inside this element (or null)', 'row.QuerySelector("button")'],
      ['SetStyle("--var", "0.4")', 'one inline style; best for CSS variables (HtmlUi.Css)', 'e.SetStyle("--progress", "0.4")'],
      ['HasAttribute("checked")', 'read control state on change events', 'SetShake(e.Target.HasAttribute("checked"))'],
    ],
    example: `var volume = page.Get("volume");
volume.AddEventListener("input", _ => SetVolume(RangeValue.Of(volume).Fraction));
volume.AddEventListener("change", _ => Save());`,
  },
  'Events & services': {
    intro: 'Behaviour arrives as events named like the web\'s. Replace services when the platform has no files (Android/web) or needs custom devices.',
    rows: [
      ['click', 'pointer, Enter, gamepad A', 'e.OnClick(() => …)'],
      ['input', 'value changing live (drag, typing)', 'AddEventListener("input", …)'],
      ['change', 'value finished (release, blur, Enter)', 'AddEventListener("change", …)'],
      ['focus / blur', 'does not bubble', 'element ⇒ sound hook'],
      ['cancel / close', 'Escape/B; dialog closed', 'dialog.AddEventListener("cancel", …)'],
      ['scroll / pointerdown|up|enter|leave', 'raw pointer + scrolling', 'drag handling, hover sounds'],
      ['PreventDefault()', 'stop the page\'s next action', 'inside any handler'],
      ['IResourceLoader', 'pages in memory for file-less platforms', 'new HtmlUiServices { Loader = mine }'],
      ['ILocalFonts / keyboard / clipboard', 'system fonts, device keyboard, clipboard seams', 'HtmlUiServices fields'],
    ],
    example: `page.FocusChanged += el => PlayFocusSound();
page.Activated += el => PlayConfirmSound();
e.AddEventListener("click", ev => ev.PreventDefault());`,
  },
};

export default function ApiReference() {
  const [surface, setSurface] = React.useState<Surface>('HtmlUiView');
  const s = SURFACES[surface];
  return (
    <div>
      <PageHeader
        eyebrow="Reference · C# API"
        title="C# API reference"
        lead="Find the exact C# member for a task. This reference groups members by type. Each row gives a signature, a one-line meaning and a call you can copy. The contracts come from architecture.md section 5."
        accent="#6B2C91"
      />
      <div className="mb-2 flex flex-wrap gap-2">
        <Badge variant="purple">HtmlUi.Unity</Badge><Badge variant="blue">HtmlUi.Engine</Badge>
        <Badge variant="teal">HtmlUi.Dom</Badge><Badge variant="orange">HtmlUi.Css</Badge>
      </div>
      <Segmented label="type" value={surface} onChange={setSurface} options={Object.keys(SURFACES) as Surface[]} />
      <P>{s.intro}</P>
      <DataTable head={['Member', 'Meaning', 'Call it like']} rows={s.rows} />
      <CodeBlock code={s.example} language="csharp" />
      <SectionHeader accent="#0078D7" icon={<Braces size={16} strokeWidth={1.5} />}>RangeValue for sliders and progress bars</SectionHeader>
      <CodeBlock language="csharp" code={`using HtmlUi.Dom;

double f = RangeValue.Of(slider).Fraction;  // 0..1 — live previews
double v = RangeValue.Of(slider).Value;     // min..max
int amount = (int)RangeValue.Of(slider).Value;  // <input type=range min=1 max=99 step=1>`} />
      <P>
        Sliders and <InlineCode>&lt;progress&gt;</InlineCode> also expose that position to CSS as <InlineCode>var(--value)</InlineCode>. Read the
        position in C# with <InlineCode>RangeValue</InlineCode>. Paint it in CSS with <InlineCode>::before</InlineCode> and{' '}
        <InlineCode>::after</InlineCode>. Neither calculation measures pixels.
      </P>
      <SectionHeader accent="#0078D7" icon={<Braces size={16} strokeWidth={1.5} />}>Connect a screen, step by step</SectionHeader>
      <Procedure
        title="wire a screen so it survives hot reload"
        steps={[
          <>Declare the usings you need: <InlineCode>HtmlUi.Css</InlineCode> (QuerySelector, SetStyle), <InlineCode>HtmlUi.Dom</InlineCode> (Element, OnClick, RangeValue), <InlineCode>HtmlUi.Engine</InlineCode> (UiPage, Get, AddFromTemplate), <InlineCode>HtmlUi.Unity</InlineCode> (HtmlUiView).</>,
          <>Keep a reference to your <InlineCode>HtmlUiView</InlineCode>. Subscribe to <InlineCode>Loaded</InlineCode> once in <InlineCode>Awake</InlineCode>; connect every handler inside the handler. <InlineCode>Loaded</InlineCode> fires after the first load and after every reload and <InlineCode>Translation</InlineCode> change, because each time the page is new.</>,
          <>Reach elements by <InlineCode>id</InlineCode> with <InlineCode>page.Get("id")</InlineCode> — it throws and suggests the nearest id when missing. Use <InlineCode>GetElementById</InlineCode> (null when missing) only when absence is expected.</>,
          <>Change looks by class or attribute (<InlineCode>ClassList.Set</InlineCode>, <InlineCode>SetAttribute("open", "")</InlineCode>, <InlineCode>ToggleAttribute</InlineCode>), never by building a style string. Reserve <InlineCode>SetStyle</InlineCode> for one CSS variable the stylesheet reads. Setting the current value again is free.</>,
          <>Hook reactions with <InlineCode>OnClick</InlineCode> or <InlineCode>AddEventListener</InlineCode>. Call <InlineCode>PreventDefault()</InlineCode> inside any handler to stop the page&apos;s next action, <InlineCode>StopPropagation()</InlineCode> to keep it from parents.</>,
        ]}
        verify="clicks reach C# after every hot reload, sounds wired through FocusChanged/HoverChanged/Activated fire once, and a missing id fails loudly with a nearest-id suggestion instead of a silent no-op."
      />
      <CodeBlock language="csharp" code={`using HtmlUi.Css;                     // QuerySelector, QuerySelectorAll, SetStyle
using HtmlUi.Dom;                     // Element, OnClick, RangeValue
using HtmlUi.Engine;                  // UiPage, Get, AddFromTemplate
using HtmlUi.Unity;                   // HtmlUiView

view.Page = "shop.html";              // show another page
view.SortingOrder = 10;               // higher is in front (several views may show at once)
view.Visible = false;                 // off screen but still loaded: menus over gameplay
view.Translation = table;             // another language (reloads + raises Loaded)
view.InputEnabled = false;            // visible, but inert — set on views behind the front one
view.InputSource = mySource;          // your own IHtmlUiInputSource instead of raw devices
view.Services = new HtmlUiServices { Keyboard = myKeyboard };  // also Loader, Fonts, Clipboard
view.Loaded += loaded => { };         // after EVERY load and reload — reconnect here
UiPage page = view.Current;           // null before the first load

Element e = page.Get("id");           // throws, suggests the nearest id when missing
page.Document.GetElementById("id");   // null when it is missing
page.Document.QuerySelectorAll(".x"); // any CSS selector
e.QuerySelector(".x");                // first match inside e, or null
e.GetAttribute("value");              // text of an attribute, or null
Element row = page.AddFromTemplate("row", list);  // copy of a <template>, at the end of list
page.Get("sure").SetAttribute("open", "");        // opens a dialog; RemoveAttribute closes it
e.TextContent = "text";
e.ClassList.Add("x"); e.ClassList.Remove("x"); e.ClassList.Set("x", condition);
e.SetAttribute("disabled", ""); e.RemoveAttribute("disabled"); e.ToggleAttribute("disabled", c);
e.Hidden = true;
e.SetStyle("--progress", "0.4");      // one inline style; best for a CSS variable
e.OnClick(() => { }); e.AddEventListener("change", ev => { });
page.Focus(e);
page.FocusChanged += el => { };       // focus sound
page.HoverChanged += el => { };       // mouse over a control, or null
page.Activated += el => { };          // any control was clicked
page.ReducedMotion = true;            // @media (prefers-reduced-motion: reduce) applies
page.Cursor;                          // cursor word under the mouse — the game shows it
page.IsDragging;                      // a slider/scrollbar follows the mouse`} />
      <WrongRight
        pairs={[
          {
            title: 'Wiring after a reload',
            wrong: <>Handlers connected once in <InlineCode>Awake</InlineCode>/<InlineCode>Start</InlineCode> — after the first save the page is new and the old handlers point at a dead page (guide §10: “C# has no effect after saving”).</>,
            right: <>Everything connected inside <InlineCode>OnLoaded(HtmlUiView loaded)</InlineCode>. If saving killed your wiring, this is why.</>,
          },
          {
            title: 'Finding an element',
            wrong: <><InlineCode>page.Document.QuerySelectorAll("button")[0]</InlineCode> — order-dependent; breaks when markup changes.</>,
            right: <><InlineCode>page.Get("resume")</InlineCode> by <InlineCode>id</InlineCode>; by class (<InlineCode>QuerySelector(".name")</InlineCode>) inside template rows, where ids cannot repeat.</>,
          },
          {
            title: 'Changing looks from C#',
            wrong: <>Building style strings per state (<InlineCode>e.SetStyle("background", …)</InlineCode>) — the stylesheet stops being the single home for appearance.</>,
            right: <>Switch a class or attribute; <InlineCode>SetStyle</InlineCode> only for a variable the CSS reads (e.g. <InlineCode>--progress</InlineCode>).</>,
          },
          {
            title: 'Player text sink',
            wrong: <><InlineCode>e.InnerHtml = playerName;</InlineCode> — parses markup; player text can inject structure.</>,
            right: <><InlineCode>e.TextContent = playerName;</InlineCode> — plain text only. (<InlineCode>InnerHtml = ""</InlineCode> to clear a list is fine.)</>,
          },
          {
            title: 'Hide vs unload, front vs behind',
            wrong: <><InlineCode>view.enabled = false</InlineCode> to “close” a menu (unloads, reloads on re-enable), or leaving <InlineCode>InputEnabled</InlineCode> on behind views (they still react).</>,
            right: <><InlineCode>view.Visible = false</InlineCode> to hide; <InlineCode>InputEnabled = false</InlineCode> on views behind the front one. Higher <InlineCode>SortingOrder</InlineCode> draws in front.</>,
          },
        ]}
      />

      <SectionHeader accent="#6B2C91" icon={<Braces size={16} strokeWidth={1.5} />}>Complete controller — every surface above, in one screen</SectionHeader>
      <P>A settings controller that uses the view, the page, elements and events together. Copy it; rename the ids to match your page.</P>
      <CodeBlock language="csharp" code={`using HtmlUi.Dom;
using HtmlUi.Engine;
using HtmlUi.Unity;
using UnityEngine;

[RequireComponent(typeof(HtmlUiView))]
public sealed class SettingsScreen : MonoBehaviour
{
    private HtmlUiView view;

    private void Awake()
    {
        view = GetComponent<HtmlUiView>();
        view.SortingOrder = 10;
        view.Loaded += OnLoaded;
    }

    private void OnLoaded(HtmlUiView loaded)
    {
        UiPage page = loaded.Current;

        // View: visibility + language (Translation = null restores page texts).
        page.Get("close").OnClick(() => view.Visible = false);

        // Slider: input previews, change commits; RangeValue reads the position.
        Element volume = page.Get("volume");
        volume.AddEventListener("input",
            _ => SetVolume(RangeValue.Of(volume).Fraction));
        volume.AddEventListener("change", _ => Save());

        // Checkbox / text: state lives in attributes.
        page.Get("shake").AddEventListener("change",
            e => SetShake(e.Target.HasAttribute("checked")));
        page.Get("name").AddEventListener("change",
            e => SetName(e.Target.GetAttribute("value")));

        // Dialog filled from code first, then opened by attribute.
        page.Get("buy").OnClick(() =>
        {
            page.Get("item-name").TextContent = SelectedItem.Name; // player text: TextContent
            page.Get("sure").SetAttribute("open", "");
        });
        page.Get("confirm").OnClick(() => Buy(SelectedItem));

        // Sounds: events fire after all state has changed.
        page.FocusChanged += el => PlayFocusSound();
        page.Activated += el => PlayConfirmSound();

        // Guard game keys while a field is being edited.
        // (checked in your Update loop:  if (page.EditedField == null) ...)
    }
    // SetVolume / Save / SetShake / SetName / Buy / PlayFocusSound are your game code.
}`} />

      <SectionHeader accent="#107C10">Namespaces at a glance</SectionHeader>
      <DataTable
        head={['using', 'You get']}
        rows={[
          ['HtmlUi.Unity', 'HtmlUiView, HtmlUiServices, input sources, hot reload'],
          ['HtmlUi.Engine', 'UiPage, PageElements.Get/AddFromTemplate, loading'],
          ['HtmlUi.Dom', 'Element, ClassList, UiEvent, RangeValue, RadioGroup'],
          ['HtmlUi.Css', 'QuerySelector(All), SetStyle'],
        ]}
      />
    </div>
  );
}
