# HtmlUi architecture

This document describes how the HtmlUi package is built inside. It is for you if you want to change the package itself: it says which layer and class a change belongs to, and how to test it. If you only want to write a screen, read [`guide.md`](guide.md) instead.

| You want to | Read |
|---|---|
| find the place for a change | sections 2 and 9 |
| know what runs in a frame | section 3 |
| look up a type or the design of a layer | section 5 |
| test a change | section 8 |

A "page" is an HTML file. A "screen" is what the player sees when a page is shown. An "element" is one part of a page, such as a button or a paragraph. "The Editor" means the Unity Editor.

## 1. Goal and rules

HtmlUi shows regular HTML and CSS files inside Unity. It renders them itself, without a web view, JavaScript, uGUI widgets or UI Toolkit. A page must open unchanged in a desktop browser and look the same there. For every question about layout and paint, the browser is the reference.

The following rules hold for the whole package:

1. **The core is plain C#.** All layers except `Unity` and `Editor` set `noEngineReferences: true`. The same code runs in Unity, in tests, and in the command-line tool. You can render a page to a PNG file without the Editor.
2. **Layers depend only on layers below them** (section 2). One class has one job. A file in a core layer holds one type and has at most 500 lines.
3. **Nothing fails without a message.** An unknown tag, property, value, or selector produces a `Diagnostic` (one message about a problem in a page). The message gives the file, line, and column, plus a hint such as "did you mean ...". The engine never throws an exception because of page content, and never drops a part of a value without saying so (CSS014).
4. **New features go into registries.** A registry is one list that maps names to handlers. Do not spread `switch` statements over layers (section 9).
5. **No new memory is allocated per frame when nothing changed.** Setting an attribute, a class or a state to the value it already has must not mark the document dirty. A static page costs one textured quad (one four-corner rectangle with a texture).
6. **A value that may be missing says so in its type.** Every file starts with `#nullable enable`. A forgotten null check stops the build in `Tools~/`. Data that must be present is `required` or a constructor argument. Code does not check for it again at every use.
7. **Every piece of knowledge has one home** (section 2.1).
8. **No static field can change.** Nothing leaks from one page to another.

`Tests~/Editor/Architecture` checks the layers, the file rules, rule 6, rule 8 and a part of rule 7.

## 2. Layers

The code lives under `Runtime/`. One folder is one assembly (one compiled library) and one namespace `HtmlUi.<Layer>`. The `Editor/` folder uses `HtmlUi.Editor`.

The package targets Unity 7 (.NET 10, C# 14). It depends only on the Input System package. It knows nothing about the game that uses it.

Each layer, with its dependencies and what it owns:

| Layer | Depends on | Owns |
|---|---|---|
| `Dom` | nothing | nodes, attributes, events, HTML parser, diagnostics |
| `Css` | Dom | tokenizer, stylesheet parser, selectors, property registry, cascade, computed style, animations |
| `Text` | nothing | TrueType reading, shaping, glyph rasterising, glyph atlas |
| `Layout` | Dom, Css, Text | box tree, block, inline, flex, grid and positioned layout, open dropdown lists |
| `Paint` | Dom, Css, Text, Layout | paint order, hit testing, display list; gradients, masks and blurred text shadows baked to textures |
| `Engine` | all above | `UiPage`: loading, translation, invalidation, input, focus, scrolling, drag and drop, lists |
| `Raster` | Css, Paint, Text | software renderer of a display list (tests + CLI only, never shipped) |
| `Unity` | all but Raster | render texture, meshes, shader, canvas quad, Input System bridge, hot reload |
| `Editor` | all but Raster | menu items |

Outside Unity, `Tools~/` holds one csproj project per core layer. Each project links the same source files. `Tools~/` also holds the test runner and the `htmlui` command-line tool. A project keeps its pages in `Assets/StreamingAssets/ui/`.

### 2.1 Find the one home for shared knowledge

Before you write a loop over text or over a page, look in this table. A test fails if a row marked with * gets a second home.

| Question | Home |
|---|---|
| where do strings, comments, escapes and brackets begin and end in CSS text? * | `Css/.../StyleTextReader` |
| what is `url(...)` and what is inside it? | `Css/.../UrlFunction` |
| how is a list split at commas or spaces outside brackets? | `Css/.../TopLevelSplit`, `CommaList` |
| what is "12.5px" made of? | `ValueTokenizer.TryReadDimension` |
| how do I visit everything inside an element? * | `Element.Subtree()` (`Dom/TreeWalk`) |
| what is a button, an input, a text field? * | `Dom/FormControls` |
| which option of a select is chosen, and what is its value? | `Dom/SelectControl` |
| what style has an element? | `ElementStyles.Of(element)`, or `Find` when it may have none |
| which box has an element? | `element.GetBox()` (`Layout/ElementBox`) |
| what does a transform do, and how is it mixed with another? | the `TransformFunction` record itself |
| what is on top of what, and where is a box on the page? | `Paint/.../PaintOrder` |
| may this path be read? | `Engine/Loading/PathMapping`, used by `FolderLoader`; `MemoryResourceLoader` asks a `FolderLoader` |
| where do a copied element and its styles belong? | `Css/.../StylePlace` |
| which code draws a gradient kind? * | `GradientSampler.For`; everything else a kind decides is a member of its sampler |

## 3. Frame pipeline

Each frame, the engine reads the page, computes styles and layout, then paints the result. The stages are:

```
HTML -> HtmlParser -> Document --+
CSS  -> CssParser  -> Stylesheet-+-> StyleEngine -> ComputedStyle per element/pseudo
                                       -> LayoutEngine -> LayoutBox tree (CSS px)
                                          -> DisplayListBuilder -> DisplayList (device px vertices + batches)
                                             -> Unity: CommandBuffer into a gamma RenderTexture -> one canvas quad
                                             -> Raster: PNG
```

`Document.Dirty` decides how much of the pipeline runs. `Structure|Style` runs everything. `Layout` runs layout and paint. `Paint` runs paint only.

1. **Load.** `HtmlParser` and `CssParser` collect messages instead of failing. `Loaded` handlers of the game run after `UiPage.Prepare`, so styles and boxes exist already.
2. **Style.** `RuleIndex` finds the rules, `CascadedValues` picks the winners and `StyleResolver` computes them (section 7). `StyleEngine.Update` returns what must be redone after it.
3. **Layout.** `BoxTreeBuilder` keeps or builds boxes, the formatting contexts arrange them, and passes place the rest (section 5.4). Virtual lists look at the new scroll positions; when they build rows, this frame is laid out once more.
4. **Paint.** `DisplayListBuilder` walks the `PaintOrder` and writes vertices and batches. Unity uploads them only when `DisplayList.Version` changed.

An animation of transform, opacity, colour, or background-position must never cause layout. One exception exists: a transform that appears or disappears does cause layout. It decides where the absolute and fixed boxes inside it are placed.

Style rules are compiled when the stylesheets change. They are not compiled again when the viewport changes.

## 4. Units, coordinates, scale

Every layer uses these units and this scale:

- The y axis points down. The origin is the top left corner. This holds everywhere in the core.
- Layout works in CSS pixels (CSS px). The tag `<meta name="viewport" content="width=1920, height=1080">` sets the design size. The formula `scale = min(deviceW / width, deviceH / height)` gives the scale, and the layout viewport is `(deviceW / scale, deviceH / scale)`. Extra space on another aspect ratio becomes real layout space. Nothing is letterboxed (no empty bars).
- Without a meta tag, the design size is 1920x1080.
- Paint multiplies every coordinate by `scale`. Glyphs (single letters) are rasterised at their final device size. Text is therefore always sharp.
- Colours are sRGB floats from 0 to 1. They are not premultiplied. This holds in every layer up to the vertex. Blending happens in gamma space, as in a browser.

## 5. Contracts

A contract is the exact public surface of a layer: its types and signatures. Signatures are binding. You may add members. You may not change these. Coordinates and sizes use `float` everywhere.

The contracts are listed by layer.

### 5.1 Dom

```csharp
public enum DiagnosticSeverity { Info, Warning, Error }
public sealed record Diagnostic { Severity; string Code; string Message; string Hint; string Source; int Line; int Column; ToString() /* file(line,col): warning CODE: message Hint */ }
public sealed class DiagnosticBag { IReadOnlyList<Diagnostic> Items; /* at most MaxItems, Dropped counts the rest */ void Add(Diagnostic); void Warn(string code, string message, string hint, string source, int line, int column); void Error(...same); void Clear(); bool HasErrors; }

[Flags] public enum DirtyKind { None = 0, Paint = 1, Layout = 2, Style = 4, Structure = 8 }
[Flags] public enum ElementState { None = 0, Hover = 1, Active = 2, Focus = 4, FocusVisible = 8, Disabled = 16, Checked = 32, FocusWithin = 64, Dragging = 128, DragOver = 256, DragImage = 512, Open = 1024 }

public abstract class Node {
  Node Parent; Element ParentElement; IReadOnlyList<Node> Children; Document OwnerDocument; int SourceLine;
  string TextContent { get; set; }
  void AppendChild(Node); void InsertBefore(Node node, Node reference); void RemoveChild(Node); void Remove(); Node CloneNode(bool deep); }
public sealed class TextNode : Node { string Data { get; set; } }
public sealed class Element : Node {
  string TagName; /* lower case */ string Id; ClassList ClassList; IReadOnlyDictionary<string,string> Attributes;
  string GetAttribute(string); void SetAttribute(string, string); void RemoveAttribute(string); bool HasAttribute(string);
  bool ToggleAttribute(string, bool present); bool Hidden { get; set; } ElementState State { get; set; }
  string InnerHtml { set; }                        // parses a fragment
  // Each layer keeps its own data in an ElementData<T>, which is not public; Dom does not know the layers
  void AddEventListener(string type, Action<UiEvent>); void RemoveEventListener(string type, Action<UiEvent>);
  bool DispatchEvent(UiEvent);                     // bubbles; returns false when PreventDefault was called
  IEnumerable<Element> ChildElements; Element Closest(Func<Element,bool>); IEnumerable<Element> Subtree(); void OnClick(Action); }
public sealed class ClassList { bool Contains(string); void Add(string); void Remove(string); bool Toggle(string); void Set(string name, bool present); IReadOnlyList<string> Names; }
public sealed class Document : Node {
  Element Root; Element Head; Element Body; DirtyKind Dirty; void Invalidate(DirtyKind); void ClearDirty();
  Element GetElementById(string); Element CreateElement(string tag); TextNode CreateTextNode(string); IEnumerable<Element> AllElements() /* a copy */; IEnumerable<Element> Elements /* no copy: do not add or remove meanwhile */; }
public sealed class UiEvent { UiEvent(string type, bool bubbles = true); string Type; Element Target; Element CurrentTarget; float X, Y /* CSS px */; int Button /* -1 = none */; string Key; Element Dragged; bool Dropped /* dragend */; bool DefaultPrevented; void PreventDefault(); void StopPropagation(); }
public static class HtmlParser { Document Parse(string html, string source, DiagnosticBag); IReadOnlyList<Node> ParseFragment(string html, Document owner, string source, DiagnosticBag); }
```

`SelectControl` and `RangeValue` read what a select and a slider stand on. Game code uses them too.

### 5.2 Css

```csharp
public enum LengthKind { Auto, None, Value, MinContent, MaxContent, FitContent }
public readonly record struct Length { LengthKind Kind; float Px; float Percent; /* calc() = Px + Percent */ static Auto, None, Zero; static Length FromPx(float), FromPercent(float); float Resolve(float basis, float fallback); bool IsAuto; }
public readonly record struct Color4 { float R, G, B, A; Color4 WithAlpha(float); static Transparent, Black, White; static Color4 FromHex(int rgb); }
public readonly record struct Edges<T> { T Top, Right, Bottom, Left; }
public readonly record struct Corners<T> { T TopLeft, TopRight, BottomRight, BottomLeft; }

public enum Display { None, Block, Inline, InlineBlock, Flex, InlineFlex, Grid, InlineGrid }
public enum Position { Static, Relative, Absolute, Fixed }
public enum FlexDirection { Row, RowReverse, Column, ColumnReverse }   public enum FlexWrap { NoWrap, Wrap, WrapReverse }
public enum Align { Auto, Normal, Start, End, Center, Stretch, Baseline, SpaceBetween, SpaceAround, SpaceEvenly }
public enum TextAlign { Left, Right, Center, Justify }   public enum WhiteSpace { Normal, NoWrap, Pre, PreWrap, PreLine }
public enum Overflow { Visible, Hidden, Auto, Scroll }   public enum BoxSizing { ContentBox, BorderBox }
public enum BorderStyle { None, Solid }                  public enum TextTransform { None, Uppercase, Lowercase, Capitalize }
public enum VerticalAlign { Baseline, Top, Middle, Bottom } public enum TextOverflow { Clip, Ellipsis }
public enum ObjectFit { Fill, Contain, Cover, None }     public enum Visibility { Visible, Hidden }

public sealed class ComputedStyle {
  Display Display; Position Position; BoxSizing BoxSizing; Overflow OverflowX, OverflowY; Visibility Visibility; bool PointerEvents; int? ZIndex; float Opacity;
  Length Width, Height, MinWidth, MinHeight, MaxWidth, MaxHeight; float? AspectRatio;
  Edges<Length> Margin, Padding, Inset; Edges<float> BorderWidth; Edges<Color4> BorderColor; Edges<BorderStyle> BorderStyle; Corners<Length> BorderRadius; BorderImage BorderImage;
  FlexDirection FlexDirection; FlexWrap FlexWrap; float FlexGrow, FlexShrink; Length FlexBasis; int Order; Align JustifyContent, AlignItems, AlignSelf, AlignContent; Length RowGap, ColumnGap;
  GridTemplate GridTemplateColumns, GridTemplateRows; ImmutableArray<GridTrackSize> GridAutoColumns, GridAutoRows; GridAutoFlow GridAutoFlow; GridLine GridColumnStart, GridColumnEnd, GridRowStart, GridRowEnd; Align JustifyItems, JustifySelf;
  Color4 Color; ImmutableArray<string> FontFamily; float FontSize; int FontWeight; bool Italic; float? LineHeight /* px, null = normal */; float LetterSpacing, WordSpacing;
  TextAlign TextAlign; WhiteSpace WhiteSpace; TextTransform TextTransform; TextOverflow TextOverflow; VerticalAlign VerticalAlign; bool Underline, LineThrough;
  Color4 BackgroundColor; ImmutableArray<BackgroundLayer> Backgrounds; ImmutableArray<MaskLayer> Masks; ImmutableArray<Shadow> BoxShadows, TextShadows; ObjectFit ObjectFit; float OutlineWidth, OutlineOffset; Color4 OutlineColor; ClipPathValue ClipPath;
  ImmutableArray<TransformFunction> Transform; Length TranslateX, TranslateY; float Rotate /* deg */; float ScaleX, ScaleY; Length TransformOriginX, TransformOriginY; bool ImagePixelated;
  ImmutableArray<AnimationSpec> Animations; ImmutableArray<TransitionSpec> Transitions; string Content /* pseudo-elements, null = none */; string Cursor; }   // read-only outside Css
public sealed record Shadow { float OffsetX, OffsetY, Blur, Spread; Color4 Color; bool Inset; }
public abstract record CssImage;     // records: equal values are equal images
public sealed record UrlImage(string Address) : CssImage;
public abstract record GradientImage : CssImage { bool Repeating; ImmutableArray<GradientStop> Stops; }
public sealed record LinearGradient : GradientImage { float AngleDeg; GradientCorner Corner; }
public sealed record RadialGradient : GradientImage { Length CenterX, CenterY; bool Circle; }
public sealed record ConicGradient : GradientImage { Length CenterX, CenterY; float AngleDeg; }
public readonly record struct GradientStop { Color4 Color; Length? Position; /* conic: Percent of a turn */ }
public enum BackgroundRepeat { Repeat, NoRepeat }   public enum BackgroundSizeMode { Auto, Cover, Contain, Explicit }
public sealed record BackgroundLayer { CssImage Image; BackgroundSizeMode SizeMode; Length SizeX, SizeY; Length PositionX, PositionY; BackgroundRepeat RepeatX, RepeatY; }
public sealed record MaskLayer { CssImage Image; }
public enum BorderImageRepeat { Stretch, Repeat, Round, Space }   public readonly record struct BorderImageLength { float Factor; /* of the border width */ Length Length; }
public sealed record BorderImage { CssImage Source; Edges<Length> Slice /* Px = pixels of the picture */; bool IsFilled; Edges<BorderImageLength> Width, Outset; BorderImageRepeat RepeatX, RepeatY; }
public readonly record struct Affine2D { /* 2x3 matrix */ }
public abstract record TransformFunction { Affine2D ToMatrix(float width, float height); internal WithoutEffect, MixWith(other, t); }
// TranslateFunction, ScaleFunction, RotateFunction, SkewFunction, MatrixFunction
public enum EasingKind { Linear, CubicBezier, Steps }
public sealed record Easing { EasingKind Kind; float X1, Y1, X2, Y2; int StepCount; bool StepStart; float Evaluate(float t); }
public sealed record AnimationSpec { string Name; float Duration, Delay; Easing Easing; float Iterations /* infinity allowed */; bool Alternate, Reverse, FillForwards, FillBackwards, Paused; }
public sealed record TransitionSpec { string Property; float Duration, Delay; Easing Easing; }

public sealed record Stylesheet { IReadOnlyList<StyleRule> Rules; IReadOnlyDictionary<string, KeyframesRule> Keyframes; IReadOnlyList<FontFaceRule> FontFaces; }
public static class StyleText { void SetStyle(this Element, string property, string value); }   // edits the style attribute
public static class CssParser { Stylesheet Parse(string css, string source, int firstLine, DiagnosticBag, Func<string, string> resolveUrl = null); }
public static class SelectorParser { SelectorList Parse(string selector, string source, int line, DiagnosticBag); }
public sealed class SelectorList { bool Matches(Element); }
public static class DomQueries { Element QuerySelector(this Document, string); IReadOnlyList<Element> QuerySelectorAll(this Document, string); same on Element }
public sealed class ElementStyles { ComputedStyle Main, Before, After, Picker, PickerIcon; static ElementStyles Of(Element); static ElementStyles? Find(Element); }   // a ComputedStyle object lives as long as its element, its values change in place
public sealed class StyleEngine {
  StyleEngine(DiagnosticBag); void SetViewport(float width, float height); MediaEnvironment Environment /* size and reduced motion, for @media */; void ClearStylesheets(); void AddStylesheet(Stylesheet); /* the default styles are built in */ Func<string, string> ResolveUrl;
  DirtyKind Update(Document, double timeSeconds);   // returns what must be redone after it
  bool HasRunningAnimations { get; } }
public sealed record PropertyDefinition { string Name; bool Inherited; string Initial; bool Animatable; DirtyKind Affects; string Syntax; string Description; string Example; }
public static class PropertyRegistry { IReadOnlyList<PropertyDefinition> All; bool TryGet(string name, out PropertyDefinition); string Suggest(string unknownName); }
```

`Style` marks how much work a style change needs. A colour, transform, opacity, or background change returns `Paint`. Anything that can move a box returns `Layout`.

### 5.3 Text

```csharp
public sealed class FontFace { static FontFace Load(byte[] ttf, string name); int UnitsPerEm; float Ascender, Descender /* negative */, LineGap /* em fractions */;
  int GlyphIndex(int codePoint) /* 0 = missing */; float Advance(int glyph) /* em */; float Kerning(int left, int right) /* em */; GlyphOutline Outline(int glyph) /* em, y up */; }
public sealed class FontLibrary { void Register(string family, int weight, bool italic, FontFace face); FontChain Match(ImmutableArray<string> families, int weight, bool italic); }
public sealed class FontChain { FontFace Primary; (FontFace Face, int Glyph) Find(int codePoint); float NormalLineHeight; }
public struct ShapedGlyph { FontFace Face; int Glyph; float X; float Advance; int Cluster; }
public sealed class ShapedText { ImmutableArray<ShapedGlyph> Glyphs; float Width; }
public static class TextShaper { ShapedText Shape(string text, int start, int length, FontChain stack, float fontSize, float letterSpacing, float wordSpacing); }
public sealed class GlyphBitmap { int Width, Height, Left, Top; byte[] Coverage; }
public sealed class GlyphRasterizer { GlyphBitmap Rasterize(GlyphOutline outline, float pixelSize, float subpixelX); }
public sealed class GlyphAtlas { const int PageSize = 2048; IReadOnlyList<AtlasPage> Pages; bool TryGet(FontFace, int glyph, float pixelSize, int subpixelQuarter, out AtlasGlyph); void Reset(); int Generation; }
public sealed class AtlasPage { int Index; byte[] Pixels /* 1 byte per px, row 0 = top */; int Version; }
public readonly struct AtlasGlyph { int Page; int X, Y, Width, Height; int Left, Top; }
```

Kerning (small corrections to the space between letter pairs) comes from GPOS pair adjustment. Formats 1 and 2 are supported, extension lookups included. The `kern` table is the fallback. Browsers apply kerning, so HtmlUi does too. Letter spacing is added after every character, the last one included, as in browsers.

### 5.4 Layout

```csharp
public enum BoxKind { Element, Before, After, Anonymous, Text, Picker, PickerIcon }
public sealed class LayoutBox {
  BoxKind Kind; Element Element; ComputedStyle Style; LayoutBox Parent; IReadOnlyList<LayoutBox> Children;
  float X, Y /* border box, relative to the parent's border box, scroll not applied */; float Width, Height;
  Edges<float> Border, Padding, Margin; float ScrollX, ScrollY, ScrollWidth, ScrollHeight;
  IReadOnlyList<TextFragment> Fragments; /* for boxes that hold inline text; relative to this box */ string ImageSource;
  IReadOnlyList<TopLayerBox> TopLayer; /* on the root box: what lies above the page */ }
public sealed class TextFragment { ShapedText Shaped; ComputedStyle Style; Element Element; float X, BaselineY, Width, Top, Height; }
public interface IImageMetrics { bool TryGetSize(string url, out float width, out float height); }
public sealed class LayoutContext { FontLibrary Fonts; IImageMetrics Images; Func<string, string> ResolveUrl; float ViewportWidth, ViewportHeight; }
public sealed class LayoutEngine { LayoutBox Layout(Document, LayoutContext); }   // result also in element.GetBox()
internal interface IFormattingContext { bool DependsOnFinalHeight; SizeRange MeasureContent(LayoutBox, IBoxLayout); ContentResult LayoutContent(LayoutBox, in ContentSpace, IBoxLayout); }
internal interface IBoxLayout { LayoutContext Context; void ResolveEdges(LayoutBox, float containingWidth); SizeRange Measure(LayoutBox); BoxResult Layout(LayoutBox, in LayoutInput); SizeRange MeasureContent(LayoutBox); BoxResult Probe(LayoutBox, in LayoutInput) /* sizes only; for a parent that asks before the final layout */; }
```

Which class decides what in layout:

- `BoxTreeBuilder` turns styled elements into boxes. A box never mixes inline-level and block-level children that are in normal flow. Runs of inline content get wrapped in Anonymous boxes. An Anonymous box carries inherited properties only.
- Out-of-flow boxes, flex items and grid items are blockified in `StyleAdjuster.Blockify`, which writes `ComputedStyle.Display` during style resolution (once per element). `BoxTreeBuilder` also blockifies `LayoutBox.Display` as a safety net for boxes created without a style pass.
- `BoxLayout` is the only `IBoxLayout`. It owns everything about a box itself: edges, width, height, min and max sizes, aspect ratio, and replaced sizes. It calls the formatting context for the content. It remembers the last input and result per box. Nested measuring therefore stays linear (the work grows in proportion to the size).
- Boxes and their results outlive one frame. `BoxTreeBuilder` keeps the box of an element while its `BoxOrigin` still holds. The origin holds when the `LayoutConditions` are the same (fonts, pictures, viewport) and the `Node.ContentVersion` is the same. Every change that can move a box raises that version on the node and on all its ancestors (`Node.MarkContentChanged`). A changed text therefore lays out its ancestors and nothing beside them.
- A layout run must therefore write everything it owns again, or leave it alone. `LayoutReuseTests` compares random changes with a layout from scratch. `Document.Invalidate(DirtyKind.Layout)` lays the whole page out anew.
- An `IFormattingContext` (`BlockFormatting`, `InlineFormatting`, `FlexFormatting`, `GridFormatting`) only arranges children in a given content size. It reaches children through `IBoxLayout` alone. A new display value needs one class and one registration in `FormattingContexts`.
- `GridFormatting` runs the stages of the `Grid` folder: `WrittenTracks` (auto-fill), `GridPlacement` (cells), `GridTrackSizing` (columns first, then rows, whose heights follow from the column widths), and `GridItemPlacement`. `LayoutBox.IsFlexContainer` is true for grids too, because everything outside the two contexts treats their children alike.
- After normal flow, passes run over the finished tree. Each pass has its own class. The passes are relative offsets, positioned boxes (top-down, because a containing block needs its final size first), and scroll extents (bottom-up).
- `TopLayer` lays out the open lists of selects after the page. They are in no child list. `PaintOrder` places them with `PopupPlacement` and paints them last, with no clip, transform or opacity around them.
- Text fragments belong to the inline box that contains the text (its own `LayoutBox`), relative to that box. Text boxes stay in `Children` with size 0. They are never painted. An inline box that wraps has one box: the union of its lines.
- An inline element with block-level children is treated as a block. Browsers split the element instead.

### 5.5 Paint

```csharp
[StructLayout(LayoutKind.Sequential)] public struct PaintVertex {   // 35 floats, 140 bytes, exactly this order
  float X, Y, Z;                   // Position   device px
  float R, G, B, A;                // Color      sRGB, not premultiplied, opacity already applied (without a layer)
  float LX, LY, HX, HY;            // TexCoord0  position relative to the box centre, half size (device-scaled local px)
  float U, V, Mode, Blur;          // TexCoord1  Blur = gaussian sigma, half of Shadow.Blur
  float RTL, RTR, RBR, RBL;        // TexCoord2  corner radii
  float BT, BR, BB, BL;            // TexCoord3  border widths, or the inner/hole box (see modes)
  float CX, CY, CHX, CHY;          // TexCoord4  clip: position relative to the clip centre, clip half size
  float AX, AY, CAX, CAY;          // TexCoord5  device px per local unit, perpendicular to the x and y edges; same for the clip
  float CRTL, CRTR, CRBR, CRBL; }  // TexCoord6  corner radii of the clip
public enum PaintMode { Solid = 0, Border = 1, Texture = 2, Glyph = 3, OuterShadow = 4, InsetShadow = 5, Layer = 6 }
public enum TextureKind { None, GlyphPage, Baked, Image, Layer }
public readonly record struct TextureRef { TextureKind Kind; int Id; string Address; bool Pixelated; bool Repeat; }
public struct DrawBatch { TextureRef Texture; int IndexStart, IndexCount; int Layer /* 0 = page */; }
public sealed class DisplayList { IReadOnlyList<PaintVertex> Vertices; int VertexCount; IReadOnlyList<int> Indices; int IndexCount; IReadOnlyList<DrawBatch> Batches; int LayerCount; int Version; void Clear(); }
public sealed record BakedTexture { int Id, Width, Height; byte[] Rgba /* not premultiplied, row 0 = top */; bool Repeat; int Left, Top /* text shadows: texels from the pen */; }
public sealed class BakedTextureCache { BakedTexture Get(int id); int GetOrBake(in BakeRequest); void Trim(); /* keeps up to 16 MB that is not shown now */ }
public readonly record struct BakeRequest(Image, Mask, Width, Height, Scale, Repeat, Tile);   // equal requests share a texture; GradientTile = the size and place of one repeated tile
public sealed class PaintContext { GlyphAtlas Atlas; BakedTextureCache Baked; IImageMetrics Images; float Scale; }
public sealed class PaintOrder { static PaintOrder Of(LayoutBox root); void Build(LayoutBox root); }   // shared by painting and input
public sealed class DisplayListBuilder { void Build(PaintOrder order, PaintContext context, DisplayList output); }
public static class HitTester { LayoutBox HitTest(PaintOrder order, float x, float y); }
public static class BoxBounds { void Collect(PaintOrder order, List<(LayoutBox, PageRect)> output); bool TryGetLocal(PaintOrder order, LayoutBox box, float x, float y, out float localX, out float localY); bool TryGetBounds(PaintOrder order, LayoutBox box, out PageRect bounds); }
```

**Warning — change the shading model in both places or in neither.** `Raster/PixelShader.cs` and `Unity/Resources/HtmlUi/HtmlUiCore.hlsl` implement the same functions. The following code lists the functions they must both implement:

```
edge(l, h, a)       = saturate(0.5 + (h - |l|) * a)
box(l, h, r, a)     = r == 0 ? edge(l.x,h.x,a.x) * edge(l.y,h.y,a.y) : saturate(0.5 - sdRoundRect(l,h,r) * min(a.x,a.y))
                      r is the radius of the corner in l's quadrant
soft(l, h, r, s)    = s <= 0.01 ? box(l,h,r,a) : r == 0 ? g(l.x,h.x,s) * g(l.y,h.y,s) : 1 - phi(sdRoundRect(l,h,r) / s)
g(x, h, s)          = phi((x + h) / s) - phi((x - h) / s);  phi = normal CDF
clip                = box((CX,CY), (CHX,CHY), (CRTL..CRBL), (CAX,CAY))
Solid               = box(L,H,R)
Border              = box(L,H,R) - box(L - c, inner half, max(R - border, 0)),  inner = box shrunk by BT,BR,BB,BL, c = its centre
Texture             = box(L,H,R) * tex.a;  rgb = tex.rgb * color.rgb
Glyph               = tex.r (atlas coverage), rgb = color.rgb
OuterShadow         = soft(L,H,grow(R, HX - BB),Blur) * (1 - box(L - (BT,BR), (BB,BL), R))   hole radii R are sent; spread grows them. the element's own box is cut out
InsetShadow         = box(L,H,R) * (1 - soft(L - (BT,BR), (BB,BL), cut(R, HX - BB), Blur));  cut(r, d) = r <= 0 ? 0 : max(r - d, 0);  grow(r, d) = r <= 0 ? 0 : max(r + d, 0)
Layer               = texel of the layer at (pixel + (U,V)), premultiplied already; output = texel * color.a * clip
output              = premultiplied: a = coverage * color.a * clip; rgb = rgb * a;  blend One, OneMinusSrcAlpha
```

- Quads are inflated by one device px (shadows by 3 sigma) so the edge ramp has room.
- Transforms are applied to vertices on the CPU (2D affine). `AX = 1/|grad LX|`, `AY = 1/|grad LY|` in device space.
- For clips, the innermost clip goes to the shader. Every outer clip that the inner clip does not already imply cuts the polygons on the CPU (Sutherland-Hodgman), as a rectangle without its round corners. With no clip, `CHX = CHY = 1e6`.
- `clip-path` polygons are a second clip chain (`ClipKind.Polygon`, `EscapeState.PolygonClip`, `PaintStep.PolygonClip`), triangulated by ear clipping (`PolygonTriangulation`) and cut on the CPU one triangle at a time. The innermost rounded-rect clip still goes to the shader; only the polygon triangles force CPU cutting of the other clips.
- `background-image` gradients and masks are baked to a texture by `GradientBaker`. Baking happens at device size, or for one `background-size` tile that repeats. Moving a background only changes its UVs (its texture coordinates). It never rebakes.
- A `border-image` is drawn by `BorderImagePainter` with plain `Texture` quads. All corners lie on a grid of 1/64 px, so neighbours share exactly the same edge. Only an edge without a neighbour gets the soft ramp. Each tile is split at the centres of its first and last texel, so the sampler never mixes in the slice beside it.
- Blurred `text-shadow`s are baked too (`TextShadowPainter`, `TextShadowBaker`): the glyphs of one text fragment go into one mask, and the whole mask is blurred, as in a browser. The mask is white, so it is drawn with `PaintMode.Texture` and the colour of the shadow. Its texels are device pixels up to a sigma of 4; a larger blur gets fewer texels and is stretched, so a wide glow stays small (the limit is 1 million texels). Place, colour and opacity are not in the key and never rebake. Text, font size and blur do. Masks live in the `BakedTextureCache` under the same limits as gradients. Each blurred shadow costs one draw call.
- Glyphs under a transform that has no translate and no scale snap to a quarter px in x and to whole px in y. They map 1:1 to texels (one glyph pixel per texture pixel).
- Paint order inside a stacking context is: background, negative z, in-flow blocks, inline and text, positioned boxes with z auto or 0 in tree order, positive z. The properties `transform`, `opacity < 1`, `z-index`, and `position: fixed` create stacking contexts.
- A mask is one gradient. Pictures and lists are refused with a message. The mask cuts the background colour and all gradient layers, repeated tiles included. It does not cut background pictures.
- A box paints in steps (`PaintPhase`): decoration, image, own text, scrollbar. The text step has the scroll offset and the clip of the content. The other steps do not.
- A box with `opacity < 1` fades as one picture with its descendants. `PaintTraversal` marks its steps as an `OpacityGroup`. `GroupOpacity` decides when the group ends, from the shapes that were really written:
  - No two shapes overlap: the opacity is multiplied into the vertex colours. This gives the same picture and costs no draw call. The letters of a line count as one shape. A border leaves its inside free.
  - Shapes overlap: the batches of the group get a `DrawBatch.Layer`, and one `PaintMode.Layer` quad shows that layer. A layer is a transparent texture as large as the page. Renderers draw layer 1, 2, ... and then the page, each with its batches in order, so no target is left and loaded again.
  - Groups that do not overlap share a layer at their own place (`LayerPacker`). A group that overlaps another one is moved to a free place in the layer, and U, V of its quad say how far. Only a group inside a layered group, or one without a free place, needs a further layer.
  - There are at most 4 layers (8 MB each at 1920x1080). Groups that find no room fade the cheap way, where overlapping shapes show through. In Unity the layers are temporary render textures: a page that is not redrawn holds none.
- Painters do not apply the opacity of a box. `PaintStep.Opacity` is 1 in a sequence.

### 5.6 Engine

```csharp
public interface IResourceLoader { bool TryReadText(string path, out string text); bool TryReadBytes(string path, out byte[] bytes); string? Resolve(string basePath, string relative) /* null = outside the folder */; }
public sealed class FolderLoader(string root, Action<string>? warn = null) : IResourceLoader;   // the game and the CLI read pages with it
public sealed class MemoryResourceLoader : IResourceLoader { MemoryResourceLoader Add(string path, string text); MemoryResourceLoader Add(string path, byte[] bytes); }   // files already in memory; Add from any thread
public interface ILocalFonts { bool TryRead(string name, out byte[] bytes); }                    // SystemFonts by default
public static class RuntimeImage { bool TryGetName(string url, out string name); }
public enum NavDirection { Left, Right, Up, Down }
public enum EditKey { Left, Right, Home, End, Backspace, Delete, SelectAll }
public sealed class UiPage {
  static UiPage Load(string path, IResourceLoader loader, IImageMetrics images, ILocalFonts? fonts = null);
  Document Document; DiagnosticBag Diagnostics; DisplayList DisplayList; GlyphAtlas Atlas; BakedTextureCache Baked; LayoutBox RootBox; float Scale;
  void SetViewport(int deviceWidth, int deviceHeight); void Prepare(double timeSeconds) /* first styles and layout, before listeners are connected; no events */; bool Update(double timeSeconds) /* true = redraw */;
  bool ReducedMotion { get; set; } string? Cursor; bool IsDragging; bool MoveFocus(bool backwards = false) /* Tab */;
  void PointerMove(float x, float y); void PointerDown(int button); void PointerUp(int button); void PointerLeave(); void Wheel(float dx, float dy);
  bool Navigate(NavDirection); bool Submit(); bool Cancel(); bool Grab(); bool CancelDrag(); Element DraggedElement; Element HitTest(float x, float y);
  Element FocusedElement; bool Focus(Element, bool visible = true); void Blur(); Element ModalRoot /* last <dialog open>, or null */;
  Element EditedField; void TypeText(string); void PressEditKey(EditKey, bool select = false, bool word = false); string SelectedText;
  event EventHandler<FocusChangedEventArgs> FocusChanged; event EventHandler<HoverChangedEventArgs> HoverChanged; event EventHandler<ActivatedEventArgs> Activated; }
public sealed class TranslationTable { static TranslationTable Parse(string file); string Translate(string text); IReadOnlyDictionary<string, string> Texts; IReadOnlyList<string> BadLines; }
public static class PageTexts { void Translate(Document, TranslationTable); IReadOnlyList<string> Collect(Document); }
public static class RadioGroup { void Choose(Element radio); }
public static class PageElements { Element Get(this UiPage, string id); Element AddFromTemplate(this UiPage, string templateId, Element parent); }
public static class PageLists {
  PageList<TItem, TKey> AddList(this UiPage, string templateId, Element container, Func<TItem, TKey> key, Action<Element, TItem> fill);
  PageList<TItem, TKey> AddVirtualList(this UiPage, string templateId, Element container, float rowHeight, Func<TItem, TKey> key, Action<Element, TItem> fill); }
public sealed class PageList<TItem, TKey> { int Count; void Update(IEnumerable<TItem>); Func<TItem, TItem, bool>? IsUnchanged { get; set; }
  Element? RowOf(TKey); bool TryGetItem(Element? inside, out TItem); void OnClick(string selector, Action<TItem>); bool ScrollTo(TKey); bool Focus(TKey); }
```

Positions that you pass to `UiPage` are in device px. Inside the engine, everything is in CSS px.

`Frame/FramePipeline` runs the stages that `Document.Dirty` asks for. `Input/PageInput` combines the parts of the input. It is the only class that knows all of them. Each input class decides one thing:

| Class | Decides |
|---|---|
| `PointerController` | hover chain, active chain, what counts as a click |
| `FocusController`, `FocusRules`, `ModalScope` | who has the focus, who can have it, what an open dialog blocks |
| `SpatialNavigation`, `NavigationHints` | where a direction leads: `data-nav-*` first, then the nearest control; no wrapping |
| `TabOrder` | where the Tab key goes |
| `ScrollController`, `ScrollbarDrag` | scroll positions: wheel, bringing the focus into view, the thumb |
| `FocusNavigator` | which controls a direction can choose from (up and down: those of the same `PageList` first), and the first one without a focus |
| `ClickActions` | what a click, the submit key and the back key do |
| `ElementCommands` | what pages do without code: `command`, `commandfor`, `data-cancel` |
| `Drag/DragInput` | when a press becomes a drag; gives all input to the drag while there is one |
| `Drag/DragController` | one drag from `dragstart` to `dragend`: order of events, `:dragging` and `:drag-over`, what accepts |
| `Drag/KeyDrag` | the drag without a pointer: picking up, where the focus can go, where it goes afterwards |
| `Drag/DragImage`, `DragRules` | the copy that follows the pointer; what can be dragged and dropped on |
| `Forms/FormInput` | which control a press, drag, click or direction changes, `input` and `change` events |
| `Forms/SelectInput` | opening the list of a select, moving in it, choosing |
| `Popup` | what dismisses something that is open above the page, and where the focus returns; knows nothing of selects |
| `Forms/TextField`, `TextEditor`, `TextBoundaries` | one edit session; text with caret and selection; where characters and words end |

The folder `Lists` keeps rows in step with a list of the game:

| Class | Decides |
|---|---|
| `PageList` | which item has which row, when a row is filled, who gets the focus of a removed row |
| `ChildOrder` | which children have to move; it knows nothing about lists |
| `RowWindow` | which rows of a virtual list are near the visible part, and the empty elements in place of the others |
| `RowControls` | which controls the keys can reach in a row that has no styles yet |

- A virtual list listens to no event. `UiPage` calls `IPageRows.Follow` before each frame, which reads the scroll position, and again after a layout, which can change it. When rows were built, the same frame is laid out once more. So every way to scroll works, and no frame shows a hole.
- The arrow keys and Tab look at built rows only. `UiPage` therefore calls `IPageRows.PrepareStep` first. It builds the nearest rows with a control on both sides of the focus.
- An even number of missing rows is replaced by two empty elements and an odd number by one. This keeps the parity of `:nth-child`.

These rules hold for all input:

- Events are sent after all state has changed. A handler can therefore call the page again or remove its own element.
- The state of controls lives in attributes (`value`, `checked`, `open`). CSS and game code see it there. Only the caret and the selection are extra. `GetSelection()` and `SetSelection()` in Paint hold them.
- The copy that follows a drag is a clone in a `<drag-image>` element, the last child of `<html>`, so no clip, stacking context or layout of the page touches it. `StylePlace` makes selectors and inheritance see the clone at the place of its original. `DomQueries` on the document leave it out.
- While the list of a select is open, the focus is on one of its options.
- `TextField` sets the caret and the selection. `Paint/Display/TextFieldPainter` draws them.
- Sliders and `<progress>` give their position to CSS as the variable `--value` (`Dom/RangeValue`, set in `StyleEngine`). The user agent stylesheet draws them with `::before` and `::after`. There is no special drawing code.

### 5.7 Unity

| Type | Job |
|---|---|
| `HtmlUiView : MonoBehaviour` | the one component a scene needs: `Page` path, `SortingOrder`, `Visible`, `InputEnabled`, `Translation`, `InputSource`, `Services`, runtime textures, `UiPage Current`, `event Loaded` (also after hot reload) |
| `HtmlUiRenderer` | meshes + CommandBuffer into the gamma RenderTexture, only when `Update` returned true |
| `HtmlUiSurface` | overlay `Canvas` + `CanvasRenderer` with one quad showing the texture |
| `IHtmlUiInputSource`, `DeviceInputSource` | where input comes from: raw devices by default, a game can plug in its own action map |
| `HtmlUiInput` | turns the source into `UiPage` calls (repeat, hover, press) |
| `TextEditing` | characters, caret keys and clipboard for the text field that is being edited |
| `HtmlUiServices` | what a page needs from the computer, each part replaceable: `IResourceLoader`, `ILocalFonts`, `IHtmlUiKeyboard`, `IHtmlUiClipboard` |
| `HtmlUiPageHost`, `PageLifeCycle`, `LoadedPage` | when a page is loaded, updated and drawn; what lives exactly as long as one page |
| `HtmlUiTextures` | glyph pages, baked textures, image files and `runtime:` textures registered by game code |
| `HtmlUiHotReload` | Editor and development builds: watches the folder and reloads the page |

The page draws into `RenderTexture(ARGB32, RenderTextureReadWrite.Linear)`. Blending therefore happens on raw sRGB values. The composite shader converts to linear for the Linear colour space. The vertex shader converts device px to clip space itself with `_HtmlUiViewport`. `CommandBuffer.SetViewProjectionMatrices` is documented as incompatible with URP (`Documentation/en/ScriptReference/Rendering.CommandBuffer.SetViewProjectionMatrices.html`).

## 6. Supported HTML

The tags are listed in `Dom/HtmlTags.cs`. The kinds of `input` are listed in `Dom/FormControls.cs`.

Anything else is laid out as `display: inline`. The engine also reports it with a message. `<script>` is ignored with an info diagnostic.

Default styles are normal CSS text in `Css/Cascade/UserAgentStylesheet.cs`. Nothing has to be installed. Authors find the supported list in [`guide.md`](guide.md), section 8.

## 7. Supported CSS

[`css-reference.md`](css-reference.md) is generated from the property and pseudo-class tables. Anything that is missing is listed in [`guide.md`](guide.md), section 8, with a replacement. Missing items are always reported. They are never ignored without a message.

Styles are computed in three stages. `RuleIndex` finds the rules that match an element. `CascadedValues` keeps the winning declaration per property. `StyleResolver` computes them.

Each element has a `StyleSlot` per box. A `StyleSlot` remembers what its style was computed from (`StyleContext`). The style is computed again only when that differs.

Animations never touch this. `StyleAnimator` keeps the running transitions and keyframes. It writes an `AnimatedStyle` over the computed one each frame.

## 8. Tests and tools

Check a change with the tests. They pass when they report no failures.

- Tests are NUnit files in `Tests~/Editor/<Layer>/`. Run them with `Tools~/test.ps1 [-Layer Css] [-Filter text]`. This needs no Editor. To run them in the Unity Test Runner too, rename `Tests~` to `Tests` in a local copy.
- `.editorconfig` holds the style rules. The projects in `Tools~` turn a violation in `Runtime/` into an error.
- `Tests~/Editor/Conformance` compares 82 small pages with positions, sizes, text lines, and colours captured from a browser (`Tools~/capture-layout.ps1`). It also loads every page of the guide, and `CombinedFeaturesTests` loads every page in `Documentation~/examples`. None of them may give a message.
- `Tests~/Editor/Unity/GpuMatchesRasterTests` runs only in the Unity Test Runner. The shader must give the same picture as the C# renderer, for the first frame and after a change. `Tools~/test.ps1` cannot run it, so run it in the Editor before each release that touches `Runtime/Unity`.
- Every cache, and every check that skips work, needs a "same size, other content" test. See below.
- `Tools~/htmlui.ps1`: see section 12 of the [guide](guide.md#12-use-the-command-line-tool). After a change to a property definition, run `Tools~/htmlui.ps1 reference -o Documentation~/css-reference.md`.
- `Tools~/build/Unity/check-shader.ps1`: compiles `HtmlUiCore.hlsl` and `HtmlUiColor.hlsl` with `dxc` (no Unity needed), so a shader edit that breaks compilation fails in seconds instead of inside the Editor.
- `Tools~/bench.ps1`: runs the benchmarks. They only report numbers; nothing fails.

### Testing caches and skipped work

Version 0.1.2 skipped the mesh upload when the numbers of vertices, indices and batches were the same. A hover colour or a moved bar keeps all these numbers, so the screen kept the old picture. No test noticed, because the test of the renderer drew each page only once. When you add a cache or skip a step:

1. Compare what the result depends on: the full content, or a version that every change raises (`DisplayList.Version`). Counts, sizes, and first elements are not enough.
2. Test the second frame. Load a page, update it, change it, update it again, and check the new result.
3. Choose a change that keeps every cheap property. For the display list: another colour, `left`, `opacity`, a scroll. For a keyed cache: two inputs that differ only in what the key could leave out, such as polygons with the same size, point count, and first point.
4. Test the skip too: without a change, the work must not run again.

Examples: `UiPageLayoutTests.ARecolouredBoxGivesTheDisplayListANewVersion`, `ClipPathPaintTests.PolygonsThatStartAlikeKeepTheirOwnShape`, `GpuMatchesRasterTests`.

## 9. How to extend

Each kind of feature has one place to add it:

| To add | Touch |
|---|---|
| a CSS property | one `Longhand<T>` (or `ShorthandHandler`) in `Css/Properties/`, a field in `ComputedStyle`, then the layer that reads it |
| a selector pseudo-class | one row in `Css/Selectors/PseudoClasses.cs`, and an `ElementState` flag if input decides it |
| a layout mode | a `Display` value, one `IFormattingContext` and its line in `FormattingContexts` |
| a control | what it is in `Dom/FormControls`, its look in `UserAgentStylesheet`, what input does to it in `Engine/Input/Forms` |
| something that opens above the page | a box in `Layout/TopLayer`, its place in `PopupPlacement`, `Popup` for closing it |
| a message | a code of its own, reported with `DiagnosticBag`, and a row in section 9 of the guide. `GuideTests` fails without the row |
| an image kind | a `CssImage` record, its parser, one baker |
| a gradient kind | a `GradientImage` record, its reader in `GradientPreludes`, one `GradientSampler` and its line in `GradientSampler.For` |
| a transform function | one `TransformFunction` record and its line in the transform parser |
| a paint effect | a `PaintMode`, `PixelShader.cs`, `HtmlUiCore.hlsl` + `HtmlUi.shader`, section 5.5 |
| a platform without file access | `MemoryResourceLoader`, or an `IResourceLoader` of its own, set in `HtmlUiView.Services` |

### Add a CSS property

1. Add one `Longhand<T>`, or a `ShorthandHandler` for a shorthand, in `Css/Properties/`. Its syntax, initial value and flags also make the entry in `css-reference.md`.
2. Add the field to `ComputedStyle`. `Affects` says what a change costs: `Paint` for colour, transform, opacity and background, `Layout` for anything that can move a box.
3. Read the field in layout, paint or engine. No layer parses the property again. When only a part of a value can be shown, set `LimitOf` on the handler; it is then reported as CSS014.
4. Write `css-reference.md` again with the `reference` command. Do not edit the file by hand.
5. Run the tests, and render a page that uses the property.
