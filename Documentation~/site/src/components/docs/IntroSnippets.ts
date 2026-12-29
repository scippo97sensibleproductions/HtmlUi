/** Pages and C# shown on more than one of the introductory pages, or long
 *  enough to hide the page around them. Plain strings with no imports, so a
 *  script can write them to files for `htmlui.ps1 check` and `render`. */

export const HELLO_HTML = `<!doctype html>
<html>
<head><style>
  body { margin: 0; height: 100vh; display: flex; align-items: center; justify-content: center; }
  button { padding: 20px 60px; font-size: 40px; transition: scale .1s; }
  button:focus { scale: 1.1; }
</style></head>
<body data-focus-on-hover><button id="hello" autofocus>HELLO</button></body>
</html>`;

export const PAUSE_HTML = `<!doctype html>
<html lang="en">
<head>
<title>Pause</title>
<meta name="viewport" content="width=1920, height=1080">
<style>
  :root { --accent: #ffb000; }
  * { box-sizing: border-box; }
  body { margin: 0; height: 100vh; display: flex; align-items: center; justify-content: center;
         background: rgba(0, 0, 0, .7); color: #fff; font: 32px sans-serif; }
  .menu { display: flex; flex-direction: column; gap: 16px; width: 480px; }
  h1 { margin: 0 0 24px; font-size: 72px; }
  button { height: 80px; padding: 0 32px; border: 0; background: #222; color: #fff;
           font: inherit; text-align: left; transition: transform .12s; }
  button:focus { background: var(--accent); color: #000; transform: translateX(16px); }
</style>
</head>
<body data-focus-on-hover data-cancel="resume">
  <div class="menu">
    <h1 id="title">Paused</h1>
    <button id="resume" autofocus>Resume</button>
    <button id="quit">Quit</button>
  </div>
</body>
</html>`;

export const PAUSE_CS = `using HtmlUi.Engine;
using HtmlUi.Unity;
using UnityEngine;

[RequireComponent(typeof(HtmlUiView))]
public sealed class PauseScreen : MonoBehaviour
{
    private HtmlUiView view;

    private void Awake()
    {
        view = GetComponent<HtmlUiView>();
        view.Loaded += OnLoaded;
    }

    // Runs after the first load and after every reload: the page is new,
    // so connect everything again here.
    private void OnLoaded(HtmlUiView loaded)
    {
        UiPage page = loaded.Current;
        page.Get("resume").OnClick(() => view.Visible = false);
        page.Get("quit").OnClick(Application.Quit);
    }
}`;

export const HUD_HTML = `<!doctype html>
<html lang="en">
<head>
<title>HUD</title>
<meta name="viewport" content="width=1920, height=1080">
<style>
  body { margin: 0; color: #fff; font: 28px sans-serif; pointer-events: none; }
  .corner { position: absolute; padding: 16px 24px; background: rgba(0, 0, 0, .5); }
  .speed { right: 40px; bottom: 40px; font-size: 64px; }
  .health { left: 40px; bottom: 40px; width: 360px; }
  progress { width: 100%; height: 20px; margin: 8px 0 0; background: rgba(255, 255, 255, .2); }
  progress::before { background: #46d369; }
  .health.low progress::before { background: #ff4040; }
  .health.low { animation: warn .5s infinite alternate; }
  @keyframes warn { to { background: rgba(120, 0, 0, .7); } }

  .goals { left: 40px; top: 40px; width: 420px; }
  .goal { padding: 6px 0; }
  .goal.done { opacity: .5; text-decoration: line-through; }
</style>
</head>
<body>
  <div class="corner goals">Goals<div id="goals"></div></div>
  <div class="corner speed"><span id="speed">0</span> km/h</div>
  <div id="health" class="corner health">Health<br><progress id="health-bar" value="1"></progress></div>

  <template id="goal"><div class="goal">Goal</div></template>
</body>
</html>`;

export const HUD_CS = `using System.Collections.Generic;
using System.Globalization;
using HtmlUi.Dom;      // Element
using HtmlUi.Engine;   // Get, AddList, PageList
using HtmlUi.Unity;
using UnityEngine;

public sealed record Goal(int Id, string Text, bool IsDone);

[RequireComponent(typeof(HtmlUiView))]
public sealed class Hud : MonoBehaviour
{
    private readonly List<Goal> goals = new() { new(1, "Find the harbour", false), new(2, "Light the lantern", false) };
    private HtmlUiView view;
    private PageList<Goal, int> list;

    private void Awake()
    {
        view = GetComponent<HtmlUiView>();
        view.Loaded += OnLoaded;
    }

    private void OnLoaded(HtmlUiView loaded)
    {
        UiPage page = loaded.Current;
        list = page.AddList("goal", page.Get("goals"), (Goal g) => g.Id, FillRow);
        list.Update(goals);
    }

    // Writes one goal into its row. Runs again with every Update.
    private static void FillRow(Element row, Goal goal)
    {
        row.TextContent = goal.Text;
        row.ClassList.Set("done", goal.IsDone);
    }

    // Call this when the player reaches a goal.
    public void Finish(int id)
    {
        int index = goals.FindIndex(g => g.Id == id);
        if (index < 0) return;
        goals[index] = goals[index] with { IsDone = true };
        list?.Update(goals);
    }

    // Call this when the car or the player changes. health is 0 to 1.
    public void Show(int speed, float health)
    {
        if (!view.IsLoaded) return;
        UiPage page = view.Current;
        page.Get("speed").TextContent = speed.ToString();
        page.Get("health-bar").SetAttribute("value", health.ToString(CultureInfo.InvariantCulture));
        page.Get("health").ClassList.Set("low", health < 0.25f);
    }
}`;

export const SETTINGS_HTML = `<!doctype html>
<html lang="en">
<head>
<title>Settings</title>
<meta name="viewport" content="width=1920, height=1080">
<style>
  * { box-sizing: border-box; }
  body { margin: 0; padding: 80px; color: #fff; background: #112; font: 28px sans-serif; }

  /* One grid row for each setting: the label takes the free space, the control 400px. */
  .row { display: grid; grid-template-columns: 1fr 400px; align-items: center;
         width: 900px; height: 80px; padding: 0 16px; }
  .row:focus-within { background: rgba(255, 255, 255, .1); }

  input[type=range] { height: 12px; background: #445; }
  input[type=range]::before { background: #ffb000; }
  input[type=range]::after { width: 24px; height: 24px; margin-top: -12px;
                             left: calc(var(--value) * (100% - 24px)); background: #fff; }
  input[type=checkbox] { width: 36px; height: 36px; border: 4px solid #fff; background: transparent; }
  input[type=checkbox]:checked { background: #ffb000; }

  select { padding: 8px 16px; font: inherit; color: #fff; background: #334; border: 2px solid #778; }
  select:focus, select:open { border-color: #ffb000; outline: 0; }
  select::picker-icon { color: #ffb000; }
  select::picker(select) { margin: 8px 0; color: #fff; background: #223; }
  option { padding: 8px 16px; }
  option:checked { font-weight: bold; }
  option:focus { color: #000; background: #ffb000; outline: 0; }

  button { height: 64px; padding: 0 32px; border: 0; font: inherit; color: #fff; background: #334; }
  button:focus { color: #000; background: #ffb000; outline: 0; }
  .reset { margin: 24px 0 0 16px; }

  dialog { position: fixed; inset: 0; width: 100%; height: 100%; max-width: none; max-height: none;
           margin: 0; padding: 0; border: 0; color: #fff; background: rgba(0, 0, 0, .8); }
  .box { position: absolute; left: 50%; top: 50%; width: 800px; padding: 48px;
         transform: translate(-50%, -50%); background: #222; }
</style>
</head>
<body>
  <div class="row"><label for="volume">Volume</label>
    <input id="volume" type="range" min="0" max="100" value="80" autofocus></div>
  <div class="row"><label for="shake">Camera shake</label>
    <input id="shake" type="checkbox" checked></div>
  <div class="row"><label for="quality">Quality</label>
    <select id="quality">
      <option value="low">Low</option>
      <option value="medium">Medium</option>
      <option value="high" selected>High</option>
    </select></div>
  <button class="reset" commandfor="sure" command="show-modal">Reset to defaults</button>

  <dialog id="sure" data-cancel="keep">
    <div class="box">
      <p>Reset all settings?</p>
      <button id="keep" commandfor="sure" command="close" autofocus>Keep them</button>
      <button id="reset" commandfor="sure" command="close">Reset</button>
    </div>
  </dialog>
</body>
</html>`;

export const SETTINGS_CS = `using HtmlUi.Dom;      // RangeValue, SelectControl
using HtmlUi.Engine;   // UiPage, Get
using HtmlUi.Unity;
using UnityEngine;

[RequireComponent(typeof(HtmlUiView))]
public sealed class SettingsScreen : MonoBehaviour
{
    private void Awake() => GetComponent<HtmlUiView>().Loaded += OnLoaded;

    private void OnLoaded(HtmlUiView view)
    {
        UiPage page = view.Current;
        var volume = page.Get("volume");
        var shake = page.Get("shake");
        var quality = page.Get("quality");

        // Show what was saved. Setting a value from C# sends no event.
        volume.SetAttribute("value", PlayerPrefs.GetInt("volume", 80).ToString());
        shake.ToggleAttribute("checked", PlayerPrefs.GetInt("shake", 1) == 1);
        quality.SetAttribute("value", PlayerPrefs.GetString("quality", "high"));
        ApplyVolume();

        // input arrives while the slider moves, change once when the player is done.
        volume.AddEventListener("input", _ => ApplyVolume());
        volume.AddEventListener("change", _ => PlayerPrefs.SetInt("volume", (int)RangeValue.Of(volume).Value));
        shake.AddEventListener("change", _ => PlayerPrefs.SetInt("shake", shake.HasAttribute("checked") ? 1 : 0));
        quality.AddEventListener("change", _ => PlayerPrefs.SetString("quality", SelectControl.ValueOf(quality)));

        // The dialog opens and closes by itself. C# does only the reset.
        page.Get("reset").OnClick(() =>
        {
            PlayerPrefs.DeleteKey("volume");
            PlayerPrefs.DeleteKey("shake");
            PlayerPrefs.DeleteKey("quality");
            view.Reload();   // Loaded runs again and shows the defaults
        });

        void ApplyVolume() => AudioListener.volume = (float)RangeValue.Of(volume).Fraction;
    }
}`;

export const MEMORY_CS = `using System.Collections;
using HtmlUi.Engine;   // MemoryResourceLoader
using HtmlUi.Unity;    // HtmlUiView, HtmlUiServices
using UnityEngine;
using UnityEngine.Networking;

// The HtmlUiView is disabled in the scene, so it does not look for files too early.
public sealed class PagesFromMemory : MonoBehaviour
{
    [SerializeField] private HtmlUiView view;

    private static readonly string[] Files = { "hello.html" };   // every page, stylesheet, font and picture

    private IEnumerator Start()
    {
        var loader = new MemoryResourceLoader();
        foreach (string file in Files)
        {
            using var request = UnityWebRequest.Get(Application.streamingAssetsPath + "/ui/" + file);
            yield return request.SendWebRequest();
            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError(file + ": " + request.error);
                yield break;
            }
            loader.Add(file, request.downloadHandler.data);
        }
        view.Services = new HtmlUiServices { Loader = loader };
        view.enabled = true;
    }
}`;

export const DRAG_CS = `foreach (var slot in page.Document.QuerySelectorAll(".slot"))   // using HtmlUi.Css;
{
    slot.AddEventListener("dragover", e =>
    {
        bool isFree = slot.QuerySelector(".item") == null;
        bool fits = slot.GetAttribute("data-accepts") is not { } kind || kind == e.Dragged.GetAttribute("data-kind");
        if (isFree && fits) e.PreventDefault();                 // accept: a drop is welcome here
    });
    slot.AddEventListener("drop", e => slot.AppendChild(e.Dragged));
}`;

export const GRID_CS = `var slots = page.AddList("slot", page.Get("slots"), (Item i) => i.Id, (slot, item) =>
{
    slot.QuerySelector(".name").TextContent = item.Name;                                  // using HtmlUi.Css;
    slot.QuerySelector(".count").TextContent = item.Count > 1 ? item.Count.ToString() : "";
});
slots.OnClick(".slot", item => ShowDetails(item));
slots.Update(items);`;

export const SELECT_CS = `var resolution = page.Get("resolution");
resolution.AddEventListener("change", _ => SetResolution(SelectControl.ValueOf(resolution)));   // using HtmlUi.Dom;
resolution.SetAttribute("value", "2560x1440");   // choose from C#; sends no event`;
