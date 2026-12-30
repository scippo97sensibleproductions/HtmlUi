import * as React from 'react';
import { Braces, Search } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Callout, CodeBlock, DataTable, DocLink, InlineCode, PageHeader, P, SectionHeader, WrongRight } from '@/components/docs';
import { ApiMembers, type ApiMember } from '@/components/docs/ApiMembers';

interface ApiType {
  name: string;
  namespace: 'HtmlUi.Unity' | 'HtmlUi.Engine' | 'HtmlUi.Dom' | 'HtmlUi.Css';
  intro: string;
  members: readonly ApiMember[];
  example?: string;
}

const NEW = '0.1.4';

const TYPES: readonly ApiType[] = [
  {
    name: 'HtmlUiView', namespace: 'HtmlUi.Unity',
    intro: 'The component in the scene. It loads one page, draws it and gives it input.',
    members: [
      { code: 'string Page { get; set; }', meaning: 'Path of the page below the ui folder, "index.html" at first. A new value loads the other page.' },
      { code: 'event Action<HtmlUiView> Loaded', meaning: 'After the first load and after every reload. The page is new each time, so connect everything here.' },
      { code: 'UiPage Current { get; }', meaning: 'The page that is shown, or null before the first load.' },
      { code: 'bool IsLoaded { get; }', meaning: 'For code that starts too late for the first Loaded.' },
      { code: 'bool Visible { get; set; }', meaning: 'false takes the page off the screen and keeps it loaded.' },
      { code: 'bool InputEnabled { get; set; }', meaning: 'false: the page is visible but does not react. Every visible view gets input, so set this on the views behind the front one.' },
      { code: 'int SortingOrder { get; set; }', meaning: 'The view with the higher number is in front.' },
      { code: 'void Reload()', meaning: 'Loads the page again, for example after new files came in.' },
      { code: 'TranslationTable Translation { get; set; }', meaning: 'Shows the page in another language and loads it again. null brings the original texts back.' },
      { code: 'void RegisterTexture(string name, Texture texture)', meaning: 'Pages can show the texture as runtime:name. Stays registered across reloads.' },
      { code: 'void RegisterTexture(string name, Texture texture, bool everyFrame)', meaning: 'With everyFrame: true the page is drawn again each frame, for video and cameras.' },
      { code: 'void MarkTextureChanged(string name)', meaning: 'Draws the page again after you changed a texture that is not registered with everyFrame.' },
      { code: 'void UnregisterTexture(string name)', meaning: 'Ends the registration.' },
      { code: 'IHtmlUiInputSource InputSource { get; set; }', meaning: 'Your own input instead of the devices. null goes back to them.' },
      { code: 'HtmlUiServices Services { get; set; }', meaning: 'Where files, fonts, keyboard and clipboard come from. The page starts again in the next frame.' },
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
        page.Get("quit").OnClick(Application.Quit);
    }
}`,
  },
  {
    name: 'UiPage', namespace: 'HtmlUi.Engine',
    intro: 'One loaded page: its elements, its focus and its state.',
    members: [
      { code: 'Element Get(string id)', meaning: 'The element with this id. When it is missing, throws a KeyNotFoundException that names the nearest id.' },
      { code: 'Document Document { get; }', meaning: 'The element tree, for GetElementById and QuerySelectorAll.' },
      { code: 'Element AddFromTemplate(string templateId, Element parent)', meaning: 'Adds one copy of a <template> to the end of parent. The template holds exactly one element.' },
      { code: 'PageList<TItem, TKey> AddList<TItem, TKey>(string templateId, Element container, Func<TItem, TKey> key, Action<Element, TItem> fill)', meaning: 'Keeps the rows of container in step with your data. See PageList.', since: NEW },
      { code: 'PageList<TItem, TKey> AddVirtualList<TItem, TKey>(string templateId, Element container, float rowHeight, Func<TItem, TKey> key, Action<Element, TItem> fill)', meaning: 'The same for thousands of rows of equal height. Builds only the rows near the visible part. rowHeight is the distance from row to row in CSS px.', since: NEW },
      { code: 'Element FocusedElement { get; }', meaning: 'The element with the focus, or null.' },
      { code: 'bool Focus(Element element, bool visible = true)', meaning: 'Moves the focus. False when the element cannot have it. visible decides whether :focus-visible applies.' },
      { code: 'void Blur()', meaning: 'Takes the focus away.' },
      { code: 'event EventHandler<FocusChangedEventArgs> FocusChanged', meaning: 'The focus moved; FocusChangedEventArgs.Element can be null. Good for a sound.' },
      { code: 'event EventHandler<HoverChangedEventArgs> HoverChanged', meaning: 'The pointer came to another control, or null when it left.' },
      { code: 'event EventHandler<ActivatedEventArgs> Activated', meaning: 'Any control was clicked and no listener prevented it.' },
      { code: 'Element EditedField { get; }', meaning: 'The text field that is being edited, or null. Game keys should wait while there is one.' },
      { code: 'string SelectedText { get; }', meaning: 'The selected text in the edited field, or "".' },
      { code: 'Element ModalRoot { get; }', meaning: 'The open dialog, or null.' },
      { code: 'Element DraggedElement { get; }', meaning: 'The draggable on its way, by pointer or by keys, or null.', since: NEW },
      { code: 'bool Grab()', meaning: 'What G and gamepad X do: picks up the focused draggable, or puts it down.', since: NEW },
      { code: 'bool CancelDrag()', meaning: 'Ends a drag without a drop. False when there is none.', since: NEW },
      { code: 'bool IsDragging { get; }', meaning: 'Something follows the pointer: a slider, a scrollbar, a text selection or a draggable.' },
      { code: 'string Cursor { get; }', meaning: 'The CSS cursor under the pointer, for example "pointer". Showing it is up to your game.' },
      { code: 'bool ReducedMotion { get; set; }', meaning: 'Makes @media (prefers-reduced-motion: reduce) apply. Belongs to the page, so set it in Loaded.' },
      { code: 'Element HitTest(float x, float y)', meaning: 'The element at a point in px of the screen, from the top left, or null.' },
      { code: 'DiagnosticBag Diagnostics { get; }', meaning: 'All messages about this page.' },
    ],
    example: `page.Focus(page.Get("play"));
page.FocusChanged += _ => PlayFocusSound();

if (page.EditedField == null && jumpAction.WasPressedThisFrame()) Jump();`,
  },
  {
    name: 'PageList<TItem, TKey>', namespace: 'HtmlUi.Engine',
    intro: 'What AddList and AddVirtualList return. Create it once for each load of the page and keep it.',
    members: [
      { code: 'void Update(IEnumerable<TItem> items)', meaning: 'Adds, removes and moves rows by key, and fills them. Focus, edited text and scroll position stay. Not allowed inside the fill method of the same list.', since: NEW },
      { code: 'void OnClick(string selector, Action<TItem> action)', meaning: 'A click on a matching part of any row, with the item of the row. Call it once, not in the fill method.', since: NEW },
      { code: 'bool TryGetItem(Element inside, out TItem item)', meaning: 'The item of the row that this element is in. Use it in listeners on the container.', since: NEW },
      { code: 'Element RowOf(TKey key)', meaning: 'The row of an item. null without such an item, or when a virtual list has not built the row.', since: NEW },
      { code: 'bool ScrollTo(TKey key)', meaning: 'Scrolls until the item is visible. False without such an item.', since: NEW },
      { code: 'bool Focus(TKey key)', meaning: 'Scrolls to the item and gives the focus to the first control in its row. False when there is none.', since: NEW },
      { code: 'int Count { get; }', meaning: 'All items, also those without a built row.', since: NEW },
      { code: 'Func<TItem, TItem, bool> IsUnchanged { get; set; }', meaning: 'Skips the fill method when it returns true. Only for items that never change themselves, such as records.', since: NEW },
    ],
    example: `list = page.AddList("player", page.Get("players"), (Player p) => p.Id, FillRow);
list.OnClick(".kick", player => Kick(player));
list.Update(players);

// any other event: listen on the container
page.Get("players").AddEventListener("change", e =>
{
    if (list.TryGetItem(e.Target, out Player player)) player.Note = e.Target.GetAttribute("value");
});`,
  },
  {
    name: 'Element', namespace: 'HtmlUi.Dom',
    intro: 'One element of a page. Its state is in its attributes and classes, where the CSS sees it too. Setting a value that is already there costs nothing.',
    members: [
      { code: 'string TextContent { get; set; }', meaning: 'The text inside. The right place for everything that players or servers write.' },
      { code: 'string InnerHtml { get; set; }', meaning: 'The markup inside. Never give it text from players.' },
      { code: 'string Id { get; set; }  ·  string TagName { get; }', meaning: 'The id and the tag name in lower case.' },
      { code: 'ClassList ClassList { get; }', meaning: 'Add(name), Remove(name), Toggle(name), Set(name, present), Contains(name), Names.' },
      { code: 'string GetAttribute(string name)', meaning: 'The text of an attribute, or null.' },
      { code: 'bool HasAttribute(string name)', meaning: 'For checked, disabled, open and others that have no value.' },
      { code: 'void SetAttribute(string name, string value)', meaning: 'SetAttribute("open", "") opens a dialog. Sends no input or change event.' },
      { code: 'void RemoveAttribute(string name)', meaning: 'Takes the attribute away.' },
      { code: 'bool ToggleAttribute(string name, bool present)', meaning: 'Sets or removes it: ToggleAttribute("disabled", !canBuy).' },
      { code: 'bool Hidden { get; set; }', meaning: 'The hidden attribute: the element takes no space and no input.' },
      { code: 'void OnClick(Action action)', meaning: 'Short form of AddEventListener for click.' },
      { code: 'void AddEventListener(string type, Action<UiEvent> handler)', meaning: 'Calls the handler for each event of this type here or in a child.' },
      { code: 'void RemoveEventListener(string type, Action<UiEvent> handler)', meaning: 'Needs the same delegate as AddEventListener.' },
      { code: 'bool DispatchEvent(UiEvent uiEvent)', meaning: 'Sends an event of your own. False when a listener prevented it.' },
      { code: 'Element Closest(Func<Element, bool> predicate)', meaning: 'This element or the nearest parent that fits, or null.' },
      { code: 'ParentElement, ChildElements, FirstElementChild, NextElementSibling, PreviousElementSibling, Subtree()', meaning: 'Ways through the tree.' },
      { code: 'void AppendChild(Node node)', meaning: 'Adds the node at the end. A node that is somewhere else moves here.' },
      { code: 'void InsertBefore(Node node, Node reference)', meaning: 'Adds the node before reference.' },
      { code: 'void Remove()  ·  void RemoveChild(Node node)', meaning: 'Takes a node out of the page.' },
      { code: 'Node CloneNode(bool deep)', meaning: 'A copy, with everything inside when deep is true.' },
    ],
    example: `page.Get("health").ClassList.Set("low", health < 0.25f);
page.Get("buy").ToggleAttribute("disabled", !canBuy);
page.Get("title").TextContent = player.Name;`,
  },
  {
    name: 'QuerySelector and SetStyle', namespace: 'HtmlUi.Css',
    intro: 'Extension methods. They need using HtmlUi.Css.',
    members: [
      { code: 'Element element.QuerySelector(string selector)', meaning: 'The first match inside this element, or null. Also on Document.' },
      { code: 'IReadOnlyList<Element> document.QuerySelectorAll(string selector)', meaning: 'All matches. Also on Element.' },
      { code: 'void element.SetStyle(string property, string value)', meaning: 'Sets one inline style; null removes it. Best for a variable that the CSS uses.' },
    ],
    example: `// CSS: .ring { rotate: calc(var(--progress) * 360deg); }
page.Get("ring").SetStyle("--progress", progress.ToString(CultureInfo.InvariantCulture));`,
  },
  {
    name: 'Document', namespace: 'HtmlUi.Dom',
    intro: 'The element tree of a page: page.Document.',
    members: [
      { code: 'Element GetElementById(string id)', meaning: 'null when it is missing. page.Get throws instead.' },
      { code: 'Element CreateElement(string tag)', meaning: 'A new element. It appears after AppendChild.' },
      { code: 'TextNode CreateTextNode(string data)', meaning: 'A new piece of text.' },
      { code: 'Element Body { get; }  ·  Head  ·  Root', meaning: 'The body, head and html elements.' },
      { code: 'IEnumerable<Element> Elements { get; }', meaning: 'All elements in the order of the page.' },
    ],
  },
  {
    name: 'UiEvent', namespace: 'HtmlUi.Dom',
    intro: 'What a listener gets. All event names are on the Input & focus page.',
    members: [
      { code: 'string Type { get; }', meaning: 'The name, such as "click".' },
      { code: 'Element Target { get; }', meaning: 'The element where it happened.' },
      { code: 'Element CurrentTarget { get; }', meaning: 'The element whose listener runs now.' },
      { code: 'float X, Y', meaning: 'Place of pointer and drag events, in CSS px from the top left corner of the page.' },
      { code: 'int Button', meaning: '0 left, 1 right, 2 middle; -1 without a button.' },
      { code: 'Element Dragged', meaning: 'The element that is dragged, in all six drag events.', since: NEW },
      { code: 'bool Dropped', meaning: 'In dragend: false when the drag was cancelled or refused.', since: NEW },
      { code: 'void PreventDefault()', meaning: 'Stops what the page would do next. In dragover it accepts the drop.' },
      { code: 'void StopPropagation()', meaning: 'Keeps the event from the parents.' },
      { code: 'new UiEvent(string type, bool bubbles = true)', meaning: 'An event of your own, for DispatchEvent.' },
    ],
  },
  {
    name: 'RangeValue, SelectControl, RadioGroup', namespace: 'HtmlUi.Dom',
    intro: 'The state of controls. RadioGroup is in HtmlUi.Engine.',
    members: [
      { code: 'RangeValue RangeValue.Of(Element element)', meaning: 'The state of a slider or a <progress>.' },
      { code: 'double Fraction { get; }  ·  double Value', meaning: 'The position from 0 to 1, and the number between Min and Max.' },
      { code: 'string SelectControl.ValueOf(Element select)', meaning: 'The value of the chosen option, or null when there is none.', since: NEW },
      { code: 'Element SelectControl.ChosenOf(Element select)', meaning: 'The chosen option, or null.', since: NEW },
      { code: 'IReadOnlyList<Element> SelectControl.OptionsOf(Element select)', meaning: 'All options.', since: NEW },
      { code: 'string SelectControl.ValueOfOption(Element option)  ·  TextOf(option)  ·  SelectOf(option)', meaning: 'The value of an option, its text, and the select it belongs to.', since: NEW },
      { code: 'void RadioGroup.Choose(Element radio)', meaning: 'Checks a radio button and clears the others of its group. Sends no events. Unity package installs before 0.1.4 did not see this class, because its .meta file was missing.' },
    ],
    example: `float volume = (float)RangeValue.Of(slider).Fraction;
string size = SelectControl.ValueOf(page.Get("resolution"));
RadioGroup.Choose(page.Get("tab-audio"));`,
  },
  {
    name: 'HtmlUiServices', namespace: 'HtmlUi.Unity',
    intro: 'Replaces what HtmlUi takes from the platform. Set only what you need; the rest keeps its default.',
    members: [
      { code: 'IResourceLoader Loader { get; init; }', meaning: 'Pages, stylesheets, pictures and fonts. Default: the folder StreamingAssets/ui.' },
      { code: 'ILocalFonts Fonts { get; init; }', meaning: 'Fonts of the computer, for pages that name a font without a file.' },
      { code: 'IHtmlUiKeyboard Keyboard { get; init; }', meaning: 'Text input: Start(), Halt() and KeyboardFrame Read(). Replace it for an on-screen keyboard.' },
      { code: 'IHtmlUiClipboard Clipboard { get; init; }', meaning: 'string Text { get; set; }.' },
    ],
  },
  {
    name: 'MemoryResourceLoader', namespace: 'HtmlUi.Engine',
    intro: 'Pages from memory. On Android and the web, StreamingAssets are not files, so the default loader finds nothing there. It also serves downloaded bundles and archives.',
    members: [
      { code: 'new MemoryResourceLoader()', meaning: 'Empty. Fill it before the view starts.', since: NEW },
      { code: 'new MemoryResourceLoader(IReadOnlyDictionary<string, byte[]> files)', meaning: 'With all files at once.', since: NEW },
      { code: 'MemoryResourceLoader Add(string path, string text)', meaning: 'Adds or replaces a file. Returns the loader, so calls can be chained.', since: NEW },
      { code: 'MemoryResourceLoader Add(string path, byte[] bytes)', meaning: 'The same for pictures and fonts. Works from any thread. Throws an ArgumentException for a path that leaves the ui folder.', since: NEW },
    ],
    example: `// The HtmlUiView is disabled in the scene until the files are there.
private IEnumerator Start()
{
    var loader = new MemoryResourceLoader();
    foreach (string path in new[] { "shop.html", "shop.css", "fonts/race.ttf" })
    {
        using var request = UnityWebRequest.Get(Application.streamingAssetsPath + "/ui/" + path);
        yield return request.SendWebRequest();
        if (request.result == UnityWebRequest.Result.Success) loader.Add(path, request.downloadHandler.data);
        else Debug.LogError(path + ": " + request.error);
    }
    view.Services = new HtmlUiServices { Loader = loader };
    view.enabled = true;
}`,
  },
  {
    name: 'IResourceLoader and FolderLoader', namespace: 'HtmlUi.Engine',
    intro: 'For files in any other place. A loader must answer at once, so have the files in memory first.',
    members: [
      { code: 'bool TryReadText(string path, out string text)', meaning: 'Reads a page or a stylesheet.' },
      { code: 'bool TryReadBytes(string path, out byte[] bytes)', meaning: 'Reads a picture or a font.' },
      { code: 'string Resolve(string basePath, string relative)', meaning: 'The path of a link, seen from the file it is in. null when it leaves the folder.' },
      { code: 'new FolderLoader(string root, Action<string> warn = null)', meaning: 'Reads from a folder that you choose, for example for mods.' },
    ],
  },
  {
    name: 'IHtmlUiInputSource', namespace: 'HtmlUi.Unity',
    intro: 'Your own input, for example from Input System actions that players can remap.',
    members: [
      { code: 'Vector2 PointerPosition { get; }  ·  bool PointerPresent { get; }', meaning: 'In px of the screen, from the bottom left as in Unity.' },
      { code: 'bool PointerPressed(int button)  ·  bool PointerReleased(int button)', meaning: 'In this frame.' },
      { code: 'Vector2 Scroll { get; }', meaning: 'Scrolling in this frame, in wheel units.' },
      { code: 'Vector2 Navigate { get; }', meaning: 'Direction of the stick or the arrow keys.' },
      { code: 'bool SubmitPressed { get; }  ·  bool CancelPressed { get; }', meaning: 'Confirm and back.' },
      { code: 'bool GrabPressed { get; }', meaning: 'Picks up and puts down. Default false: then only the pointer can drag.', since: NEW },
      { code: 'bool NextPressed { get; }  ·  bool PreviousPressed { get; }', meaning: 'Tab and Shift+Tab. Default false: then Tab does nothing.' },
    ],
  },
  {
    name: 'TranslationTable', namespace: 'HtmlUi.Engine',
    intro: 'One language, read from a text file.',
    members: [
      { code: 'TranslationTable TranslationTable.Parse(string file)', meaning: 'Reads the content of a translation file.' },
      { code: 'string Translate(string text)', meaning: 'The translation, or the same text when there is none. For texts that you set from C#.' },
      { code: 'IReadOnlyList<string> BadLines { get; }', meaning: 'Lines that could not be read.' },
      { code: 'IReadOnlyDictionary<string, string> Texts { get; }', meaning: 'All pairs.' },
    ],
  },
  {
    name: 'DiagnosticBag and Diagnostic', namespace: 'HtmlUi.Dom',
    intro: 'The messages of a page, also in the Console. All codes are on the Diagnostics page.',
    members: [
      { code: 'IReadOnlyList<Diagnostic> Items { get; }', meaning: 'At most 1000. Dropped counts the others.' },
      { code: 'bool HasErrors { get; }', meaning: 'True when at least one message is an error.' },
      { code: 'Diagnostic: Severity, Code, Message, Hint, Source, Line, Column', meaning: 'Severity is Info, Warning or Error. ToString() gives the line that the Console shows.' },
    ],
  },
];

const HOST_ROWS = [
  ['static UiPage Load(string path, IResourceLoader loader, IImageMetrics images, ILocalFonts fonts = null)', 'Loads a page without a view'],
  ['SetViewport(int width, int height), Prepare(double seconds), bool Update(double seconds)', 'Size and time. Update returns true when something must be drawn again'],
  ['PointerMove(x, y), PointerDown(button), PointerUp(button), PointerLeave(), Wheel(dx, dy)', 'The pointer, in px of the screen from the top left'],
  ['Navigate(NavDirection), MoveFocus(bool backwards), Submit(), Cancel(), Grab()', 'The keys. Each returns false when the page has no use for it'],
  ['TypeText(string), PressEditKey(EditKey, bool select, bool word)', 'Typing in the edited field'],
  ['DisplayList, Atlas, Baked, RootBox, Scale', 'What a renderer needs'],
];

export default function ApiReference() {
  const [query, setQuery] = React.useState('');
  const sections = React.useRef(new Map<string, HTMLElement>());
  const needle = query.trim().toLowerCase();
  const shown = TYPES.flatMap((type) => {
    if (!needle || type.name.toLowerCase().includes(needle)) return [type];
    const members = type.members.filter((m) => `${m.code} ${m.meaning}`.toLowerCase().includes(needle));
    return members.length > 0 ? [{ ...type, members, example: undefined }] : [];
  });

  return (
    <div>
      <PageHeader
        eyebrow="Reference · C# API"
        title="C# API reference"
        lead="Every type that a game uses, with its members. Search for a name or for what you want to do. Members with a green tag are new in 0.1.4."
        accent="#6B2C91"
      />
      <CodeBlock language="csharp" code={`using HtmlUi.Css;      // QuerySelector, QuerySelectorAll, SetStyle
using HtmlUi.Dom;      // Element, UiEvent, RangeValue, SelectControl
using HtmlUi.Engine;   // UiPage, Get, AddFromTemplate, AddList, AddVirtualList, RadioGroup,
                       // TranslationTable, MemoryResourceLoader
using HtmlUi.Unity;    // HtmlUiView, HtmlUiServices, IHtmlUiInputSource`} />
      <P>
        Without <InlineCode>using HtmlUi.Engine</InlineCode>, the compiler does not find <InlineCode>page.Get</InlineCode>: it is an
        extension method, like <InlineCode>QuerySelector</InlineCode>.
      </P>

      <div className="my-5 border border-metro-border bg-metro-card p-4">
        <label htmlFor="api-search" className="mb-1 block text-[11px] font-bold uppercase tracking-[0.5px] text-metro-text-secondary">Search members</label>
        <div className="relative max-w-md">
          <Input id="api-search" value={query} onChange={(e) => setQuery(e.target.value)} placeholder="focus, drag, texture, option…" />
          <Search size={16} strokeWidth={1.5} aria-hidden className="pointer-events-none absolute right-3 top-2.5 text-metro-text-secondary" />
        </div>
        <nav aria-label="Types" className="mt-3 flex flex-wrap gap-1.5">
          {shown.map((type) => (
            <Button key={type.name} size="sm" variant="secondary" className="h-auto min-h-8 whitespace-normal py-1 text-left normal-case tracking-normal"
              onClick={() => sections.current.get(type.name)?.scrollIntoView({ block: 'start' })}>
              {type.name}
            </Button>
          ))}
        </nav>
        {shown.length === 0 && <p role="status" className="mt-2 font-mono text-[12px] text-metro-text-secondary">Nothing matches “{query}”.</p>}
      </div>

      {shown.map((type) => (
        <section key={type.name} aria-label={type.name} className="scroll-mt-20" ref={(el) => { if (el) sections.current.set(type.name, el); else sections.current.delete(type.name); }}>
          <SectionHeader accent="#6B2C91" icon={<Braces size={16} strokeWidth={1.5} />}>{type.name}</SectionHeader>
          <P><span className="font-mono text-[12.5px] text-metro-text-secondary">{type.namespace}</span> · {type.intro}</P>
          <ApiMembers members={type.members} />
          {type.example && <CodeBlock language="csharp" code={type.example} />}
        </section>
      ))}

      <SectionHeader accent="#0078D7">For tools and tests: drive a page yourself</SectionHeader>
      <P>
        <InlineCode>HtmlUiView</InlineCode> calls these members of <InlineCode>UiPage</InlineCode> for you. Use them only when you show a
        page without a view, for example in a test.
      </P>
      <DataTable head={['Members', 'For']} rows={HOST_ROWS} />

      <Callout tone="blue" title="Events and C#">
        <p>
          Changes from C# send no <InlineCode>input</InlineCode>, <InlineCode>change</InlineCode> or <InlineCode>close</InlineCode> events.
          Only the player causes those. The table of all events is on <DocLink to="input-focus">Input &amp; focus</DocLink>.
        </p>
      </Callout>
      <WrongRight
        pairs={[
          {
            title: 'Where to connect',
            wrong: <>Finding elements in <InlineCode>Start</InlineCode> and keeping them. After a reload they belong to a page that is gone.</>,
            right: <>Everything in <InlineCode>Loaded</InlineCode>, with the elements of <InlineCode>view.Current</InlineCode>.</>,
          },
          {
            title: 'Changing the look',
            wrong: <><InlineCode>e.SetStyle("background", "red")</InlineCode>. Now the look is in two places.</>,
            right: <><InlineCode>e.ClassList.Set("low", isLow)</InlineCode>, and a rule for <InlineCode>.low</InlineCode> in the CSS.</>,
          },
          {
            title: 'Closing a menu',
            wrong: <><InlineCode>view.enabled = false</InlineCode>. It unloads the page and loads it again next time.</>,
            right: <><InlineCode>view.Visible = false</InlineCode> keeps it ready.</>,
          },
        ]}
      />
    </div>
  );
}
