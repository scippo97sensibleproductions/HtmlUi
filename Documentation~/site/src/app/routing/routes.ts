import * as React from 'react';
import { lazy, type LazyExoticComponent } from 'react';
import {
  Blocks, BookOpen, Braces, Code2, Gauge, GraduationCap, History, Home, LayoutDashboard,
  Lightbulb, MonitorPlay, Palette, Paintbrush, Rocket, ScrollText, SlidersHorizontal,
  SquareMousePointer, TerminalSquare, Timer, Workflow, type LucideIcon,
} from 'lucide-react';
import type { NextStep } from '@/components/docs';
import HomePage from '@/pages/Home';

/**
 * Route catalog — the single source of truth for navigation, page
 * orientation metadata, search terms and code-splitting.
 *
 * Every consumer derives from this array (sidebar, breadcrumbs, search,
 * home browse grid, the page outlet), so a page can never be routed but
 * not searchable, listed but not meta'd, or vice versa. Icons are stored
 * as component references, not elements: the catalog stays plain data.
 *
 * Home is eager (it is the landing/LCP page and nearly every session
 * starts there). Every other page is lazy, so its chunk loads only on
 * navigation — code-splitting over premature memoization.
 */

export const ROUTE_IDS = [
  'home', 'getting-started', 'tutorials', 'concepts', 'layout', 'styling',
  'animation', 'forms', 'input-focus', 'patterns', 'main-menu', 'showcase',
  'full-guide', 'css-reference', 'diagnostics', 'api-reference', 'glossary',
  'architecture', 'style-guide', 'changelog',
] as const;

export type RouteId = (typeof ROUTE_IDS)[number];
export type RouteHref = `#/${RouteId}`;
export type NavGroupTitle = 'Start' | 'Learn' | 'Reference' | 'Project';

export interface PageMeta {
  outcome: string;
  prereqs: readonly string[];
  next: readonly NextStep[];
}

export interface RouteDef {
  id: RouteId;
  group: NavGroupTitle;
  label: string;
  blurb: string;
  accent: string;
  icon: LucideIcon;
  searchTerms: string;
  /** Orientation strip data; absent only for the home page. */
  meta?: PageMeta;
  /**
   * Page component: an eager function component (Home) or a React.lazy
   * wrapper. Typed to match TanStack Router's RouteComponent exactly —
   * function components and lazy exotics only, no class components.
   */
  component: ((props: object) => React.ReactNode) | LazyExoticComponent<(props: object) => React.ReactNode>;
}

const GROUP_ORDER: readonly NavGroupTitle[] = ['Start', 'Learn', 'Reference', 'Project'];

export const ROUTES: readonly RouteDef[] = [
  // Start
  { id: 'home', group: 'Start', label: 'Overview', icon: Home, accent: '#0078D7', blurb: 'What HtmlUi is, and what it drew.', searchTerms: '', component: HomePage },
  {
    id: 'getting-started', group: 'Start', label: 'Getting started', icon: Rocket, accent: '#00A5A5',
    blurb: 'Install it, show your first page.', searchTerms: 'install setup unity package first button hello world android web webgl streamingassets MemoryResourceLoader hot reload',
    meta: { outcome: 'install HtmlUi and show a working button, then a pause menu', prereqs: ['Unity 7 project', 'Input System package', 'Git with SHA-256 support'], next: [{ label: 'Tutorial: three screens', href: '#/tutorials' }, { label: 'Input & focus', href: '#/input-focus' }] },
    component: lazy(() => import('@/pages/GettingStarted')),
  },

  // Learn
  {
    id: 'tutorials', group: 'Learn', label: 'Tutorial: three screens', icon: GraduationCap, accent: '#0078D7',
    blurb: 'Pause menu, HUD, settings.', searchTerms: 'tutorial build first example pause hud settings step by step',
    meta: { outcome: 'build (and verify) a pause menu, a HUD, and settings + dialog', prereqs: ['Getting started done', 'A scene with HtmlUiView'], next: [{ label: 'Patterns: lists & drag and drop', href: '#/patterns' }, { label: 'Forms & controls', href: '#/forms' }] },
    component: lazy(() => import('@/pages/Tutorial')),
  },
  {
    id: 'concepts', group: 'Learn', label: 'How HtmlUi works', icon: Lightbulb, accent: '#0078D7',
    blurb: 'Page, screen, engine model.', searchTerms: 'how it works mental model page screen engine pipeline browser',
    meta: { outcome: 'explain page vs screen vs engine without notes', prereqs: ['Overview skimmed', 'Basic HTML/CSS familiarity'], next: [{ label: 'Layout', href: '#/layout' }, { label: 'Architecture', href: '#/architecture' }] },
    component: lazy(() => import('@/pages/Concepts')),
  },
  {
    id: 'layout', group: 'Learn', label: 'Layout', icon: LayoutDashboard, accent: '#0078D7',
    blurb: 'Flex, grid, boxes, scale.', searchTerms: 'flex box-sizing gap grid grid-template-columns repeat minmax areas absolute relative overflow scroll viewport scale',
    meta: { outcome: 'lay out any row, column, HUD corner or scrolling list', prereqs: ['A page with the viewport line', 'Getting started'], next: [{ label: 'Buttons & textures', href: '#/styling' }, { label: 'Visual guide §3', href: '#/full-guide' }] },
    component: lazy(() => import('@/pages/Layout')),
  },
  {
    id: 'styling', group: 'Learn', label: 'Buttons & textures', icon: Paintbrush, accent: '#0078D7',
    blurb: 'Skins, textures, frames, shadows.', searchTerms: 'texture button background-image runtime gradient clip-path mask shadow border-radius border-image nine-slice frame text-shadow opacity',
    meta: { outcome: 'reset, skin and texture a button that survives focus', prereqs: ['A styled button from Getting started', 'An image file (optional)'], next: [{ label: 'Animation', href: '#/animation' }, { label: 'Forms & controls', href: '#/forms' }] },
    component: lazy(() => import('@/pages/Styling')),
  },
  {
    id: 'animation', group: 'Learn', label: 'Animation', icon: Timer, accent: '#FFB900',
    blurb: 'Transitions, keyframes.', searchTerms: 'transition keyframes animate steps easing duration reduced motion',
    meta: { outcome: 'pick transition vs keyframes and keep motion cheap', prereqs: ['A button with :focus styling'], next: [{ label: 'Input & focus', href: '#/input-focus' }, { label: 'Visual guide §5', href: '#/full-guide' }] },
    component: lazy(() => import('@/pages/Animation')),
  },
  {
    id: 'forms', group: 'Learn', label: 'Forms & controls', icon: SlidersHorizontal, accent: '#6B2C91',
    blurb: 'Slider, checkbox, dropdown, text.', searchTerms: 'slider range checkbox radio progress input change RangeValue --value select dropdown option ::picker combo box SelectControl RadioGroup text field',
    meta: { outcome: 'connect every control to C#, and style a dropdown and its list', prereqs: ['Layout basics (flex rows)'], next: [{ label: 'Input & focus', href: '#/input-focus' }, { label: 'Patterns: lists & tabs', href: '#/patterns' }, { label: 'C# API reference', href: '#/api-reference' }] },
    component: lazy(() => import('@/pages/Forms')),
  },
  {
    id: 'input-focus', group: 'Learn', label: 'Input & focus', icon: SquareMousePointer, accent: '#107C10',
    blurb: 'Keyboard, pad, drag and drop.', searchTerms: 'focus navigation gamepad keyboard tab autofocus data-nav data-cancel editedfield events drag and drop draggable dragstart dragover grab :dragging :drag-over :drag-image',
    meta: { outcome: 'make every control, and every drag, work by pad alone', prereqs: ['Buttons with :focus styles'], next: [{ label: 'Patterns: dialogs & lists', href: '#/patterns' }, { label: 'Examples gallery', href: '#/showcase' }] },
    component: lazy(() => import('@/pages/InputFocus')),
  },
  {
    id: 'patterns', group: 'Learn', label: 'Patterns', icon: Blocks, accent: '#D83B01',
    blurb: 'Dialogs, tabs, lists, i18n.', searchTerms: 'dialog tabs template list AddList AddVirtualList PageList virtual keyed long scroll rows leaderboard font-face translation localize texture video runtime',
    meta: { outcome: 'copy dialogs, tabs, lists, fonts and translations into real screens', prereqs: ['Getting started'], next: [{ label: 'C# API reference', href: '#/api-reference' }, { label: 'Examples gallery', href: '#/showcase' }] },
    component: lazy(() => import('@/pages/Patterns')),
  },
  {
    id: 'main-menu', group: 'Learn', label: 'Main-menu blueprint', icon: MonitorPlay, accent: '#0078D7',
    blurb: 'Splash, skewed menu, quit dialog.', searchTerms: 'main menu splash blueprint video background quit dialog profile',
    meta: { outcome: 'rebuild a production-style main menu: splash, menu, settings and quit flow', prereqs: ['Getting started', 'Patterns (dialogs)'], next: [{ label: 'Tutorial: three screens', href: '#/tutorials' }, { label: 'Examples gallery', href: '#/showcase' }] },
    component: lazy(() => import('@/pages/MainMenuGuide')),
  },
  {
    id: 'showcase', group: 'Learn', label: 'Examples gallery', icon: Gauge, accent: '#0078D7',
    blurb: 'Seven example pages, complete.', searchTerms: 'gallery examples live demo screenshots menu settings hud inventory-grid drag-inventory select panel-frames',
    meta: { outcome: 'pick an example, copy its page and connect it', prereqs: ['Nothing'], next: [{ label: 'Tutorial: three screens', href: '#/tutorials' }, { label: 'Getting started', href: '#/getting-started' }] },
    component: lazy(() => import('@/pages/Showcase')),
  },

  // Reference
  {
    id: 'full-guide', group: 'Reference', label: 'Visual guide', icon: BookOpen, accent: '#6B2C91',
    blurb: 'guide.md as a visual walkthrough.', searchTerms: 'guide walkthrough visual chapters demo',
    meta: { outcome: 'walk guide.md §1–12 as demonstrations, not paragraphs', prereqs: ['Getting started (skim is enough)'], next: [{ label: 'CSS reference', href: '#/css-reference' }, { label: 'Diagnostics & CLI', href: '#/diagnostics' }] },
    component: lazy(() => import('@/pages/GuidedGuide')),
  },
  {
    id: 'css-reference', group: 'Reference', label: 'CSS reference', icon: Code2, accent: '#107C10',
    blurb: 'Searchable properties + selectors.', searchTerms: 'css010 property selector pseudo-class units gap shadow clip-path',
    meta: { outcome: 'check any property, selector or unit in seconds', prereqs: ['Nothing — open and search'], next: [{ label: 'Diagnostics & CLI', href: '#/diagnostics' }] },
    component: lazy(() => import('@/pages/CssReference')),
  },
  {
    id: 'diagnostics', group: 'Reference', label: 'Diagnostics & CLI', icon: TerminalSquare, accent: '#E81123',
    blurb: 'Codes, CLI flags, symptoms.', searchTerms: 'html001 css010 css014 list001 list004 load002 load003 text002 error warning message check render cli flags --root --input',
    meta: { outcome: 'decode any message code and pass the pre-flight', prereqs: ['A page (even a broken one)'], next: [{ label: 'CSS reference', href: '#/css-reference' }] },
    component: lazy(() => import('@/pages/Diagnostics')),
  },
  {
    id: 'api-reference', group: 'Reference', label: 'C# API reference', icon: Braces, accent: '#6B2C91',
    blurb: 'Every public type and member.', searchTerms: 'csharp view HtmlUiView uipage element classlist get onclick registertexture HtmlUiServices PageList AddList AddVirtualList SelectControl RangeValue RadioGroup UiEvent MemoryResourceLoader IHtmlUiInputSource GrabPressed DiagnosticBag',
    meta: { outcome: 'find the exact C# member for a task, first try', prereqs: ['Getting started'], next: [{ label: 'Glossary', href: '#/glossary' }] },
    component: lazy(() => import('@/pages/ApiReference')),
  },
  {
    id: 'glossary', group: 'Reference', label: 'Glossary', icon: ScrollText, accent: '#00A5A5',
    blurb: 'One meaning per term.', searchTerms: 'definition term meaning vocabulary',
    meta: { outcome: 'pin every term to one consistent meaning', prereqs: ['Nothing'], next: [{ label: 'How HtmlUi works', href: '#/concepts' }] },
    component: lazy(() => import('@/pages/Glossary')),
  },

  // Project
  {
    id: 'architecture', group: 'Project', label: 'Architecture', icon: Workflow, accent: '#6B2C91',
    blurb: 'Layers, pipeline, dirty flags.', searchTerms: 'layers pipeline dirty paint layout engine internals',
    meta: { outcome: 'see layers, pipeline and dirty flags as diagrams', prereqs: ['Concepts page helpful but optional'], next: [{ label: 'CSS reference', href: '#/css-reference' }] },
    component: lazy(() => import('@/pages/Architecture')),
  },
  {
    id: 'style-guide', group: 'Project', label: 'Style guide', icon: Palette, accent: '#0078D7',
    blurb: 'The Metro tokens this site uses.', searchTerms: 'metro color tokens typography typography metro design',
    meta: { outcome: 'reuse the exact Metro tokens this site is built on', prereqs: ['Nothing'], next: [{ label: 'How HtmlUi works', href: '#/concepts' }] },
    component: lazy(() => import('@/pages/StyleGuide')),
  },
  {
    id: 'changelog', group: 'Project', label: 'Changelog', icon: History, accent: '#E81123',
    blurb: 'What each version contains.', searchTerms: 'version release notes upgrade 0.1.4 0.1.3 0.1.2 fixes',
    meta: { outcome: 'know what changed in 0.1.4 and what to look at again', prereqs: ['Nothing'], next: [{ label: 'Diagnostics & CLI', href: '#/diagnostics' }] },
    component: lazy(() => import('@/pages/Changelog')),
  },
];

export interface NavGroup {
  title: NavGroupTitle;
  routes: readonly RouteDef[];
}

/** Sidebar groups, derived from the catalog — never hand-maintained twice. */
export const NAV_GROUPS: readonly NavGroup[] = GROUP_ORDER.map((title) => ({
  title,
  routes: ROUTES.filter((r) => r.group === title),
}));

const ROUTE_BY_ID: ReadonlyMap<string, RouteDef> = new Map(ROUTES.map((r) => [r.id, r]));

/** Catalog lookup with the home page as the fallback for unknown ids. */
export function findRoute(id: string): RouteDef {
  return ROUTE_BY_ID.get(id) ?? ROUTES[0];
}

export function isRouteId(id: string): id is RouteId {
  return ROUTE_BY_ID.has(id);
}
