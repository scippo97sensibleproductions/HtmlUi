import type { ReactNode } from 'react';
import { Badge } from '@/components/ui/badge';
import { DocLink, InlineCode, P, PageHeader, Procedure, SectionHeader } from '@/components/docs';
import { MarkdownDoc, Toc, tocFromMarkdown } from '@/components/markdown';
import changelogRaw from '@/content/changelog.md?raw';
import { VERSION } from '@/config/site';

const TOC = tocFromMarkdown(changelogRaw);

const ADDED: readonly { title: string; text: ReactNode }[] = [
  { title: 'Grid', text: <><InlineCode>display: grid</InlineCode> for slots, tables and whole pages. See <DocLink to="layout">Layout</DocLink>.</> },
  { title: 'Dropdowns', text: <><InlineCode>&lt;select&gt;</InlineCode> for mouse, keyboard and gamepad. See <DocLink to="forms">Forms &amp; controls</DocLink>.</> },
  { title: 'Lists', text: <><InlineCode>AddList</InlineCode> and, for thousands of rows, <InlineCode>AddVirtualList</InlineCode>. See <DocLink to="patterns">Patterns</DocLink>.</> },
  { title: 'Drag and drop', text: <><InlineCode>draggable="true"</InlineCode>, also with keyboard and gamepad. See <DocLink to="input-focus">Input &amp; focus</DocLink>.</> },
  { title: 'Frames and glow', text: <><InlineCode>border-image</InlineCode> and the blur of <InlineCode>text-shadow</InlineCode>. See <DocLink to="styling">Buttons &amp; textures</DocLink>.</> },
  { title: 'Pages from memory', text: <><InlineCode>MemoryResourceLoader</InlineCode> for Android, the web and downloads. See <DocLink to="getting-started">Getting started</DocLink>.</> },
];

interface Change { title: string; see: ReactNode; act: ReactNode }

/** The changes that can make a page from 0.1.3 look or act differently. */
const CHANGES: readonly Change[] = [
  {
    title: 'Clipping boxes show their own edge',
    see: <>A box with <InlineCode>overflow: hidden</InlineCode> or <InlineCode>auto</InlineCode> now shows its own border, shadow and outline. They were cut off before. This includes text fields, checkboxes and scrolling panels. What is inside the box is still cut.</>,
    act: <>If a border, shadow or focus outline appears that you do not want, remove it: <InlineCode>border: 0</InlineCode>, <InlineCode>box-shadow: none</InlineCode> or <InlineCode>outline: 0</InlineCode>.</>,
  },
  {
    title: 'opacity fades a box as one picture',
    see: <>Overlapping parts of a faded panel, such as a button on its background, no longer show through each other.</>,
    act: <>Usually nothing. If you want to see the background through the button, give each part a half transparent colour instead, such as <InlineCode>rgba(0, 0, 0, .5)</InlineCode>.</>,
  },
  {
    title: 'text-shadow is blurred',
    see: <>A shadow with a blur, such as <InlineCode>0 0 12px #4cf</InlineCode>, was drawn sharp. Now it glows.</>,
    act: <>To keep a sharp shadow, set the third length to <InlineCode>0</InlineCode>.</>,
  },
  {
    title: 'border resets border-image',
    see: <>A <InlineCode>border-image</InlineCode> has no effect when a <InlineCode>border</InlineCode> comes after it, as in browsers.</>,
    act: <>Write <InlineCode>border-image</InlineCode> after <InlineCode>border</InlineCode>. To change only the thickness later, use <InlineCode>border-width</InlineCode>.</>,
  },
  {
    title: 'Up and down stay in a list',
    see: <>In a list made with <InlineCode>AddList</InlineCode> or <InlineCode>AddVirtualList</InlineCode>, up and down go through all rows, also those scrolled out of view, before they leave the list.</>,
    act: <>Nothing for rows that you add in another way. After you move a list to <InlineCode>AddList</InlineCode>, go through it once with the arrow keys. <InlineCode>data-nav-up</InlineCode> and <InlineCode>data-nav-down</InlineCode> on a control still come first.</>,
  },
  {
    title: 'The command-line tool finds more',
    see: <><InlineCode>check</InlineCode> now always reports mistakes in the CSS, so a build that passed can fail. Without <InlineCode>--root</InlineCode>, a page inside a <InlineCode>ui</InlineCode> folder uses that folder as its root.</>,
    act: <>Fix what it reports; each message has a hint. You can leave out <InlineCode>--root</InlineCode> where it only named the <InlineCode>ui</InlineCode> folder.</>,
  },
];

/** Summary and upgrade notes for the present release, then CHANGELOG.md as it is in the repository. */
export default function ChangelogPage() {
  return (
    <div>
      <PageHeader
        eyebrow="Project · Releases"
        title="Changelog"
        lead="What the present release adds, what can look different after you upgrade, and the complete list of changes in every version."
        accent="#E81123"
      />

      <SectionHeader accent="#107C10">
        <span className="flex flex-wrap items-center gap-2">What is new <Badge variant="blue">v{VERSION}</Badge></span>
      </SectionHeader>
      <ul className="grid gap-px border border-metro-border bg-metro-border sm:grid-cols-2 lg:grid-cols-3">
        {ADDED.map((a) => (
          <li key={a.title} className="bg-metro-card p-4">
            <h3 className="mb-1 text-[12px] font-bold uppercase tracking-wider text-metro-text">{a.title}</h3>
            <p className="text-[13px] leading-relaxed text-metro-text-secondary">{a.text}</p>
          </li>
        ))}
      </ul>
      <P>The <DocLink to="showcase">Examples gallery</DocLink> has four new pages that use them.</P>

      <SectionHeader accent="#D83B01">Upgrade from 0.1.3</SectionHeader>
      <P>These changes can make a page look or act differently:</P>
      <div className="my-4 border border-metro-border">
        {CHANGES.map((c) => (
          <section key={c.title} className="border-b border-metro-border last:border-b-0">
            <h3 className="border-b border-metro-border-subtle bg-metro-surface px-4 py-2 text-[12px] font-bold text-metro-text">{c.title}</h3>
            <div className="grid sm:grid-cols-2">
              <div className="border-b border-metro-border-subtle bg-metro-card px-4 py-3 sm:border-b-0 sm:border-r">
                <p className="mb-1 text-[10px] font-bold uppercase tracking-[0.5px] text-metro-text-secondary">What you see</p>
                <p className="text-[13px] leading-relaxed text-metro-text-body">{c.see}</p>
              </div>
              <div className="bg-metro-card px-4 py-3">
                <p className="mb-1 text-[10px] font-bold uppercase tracking-[0.5px] text-metro-text-secondary">What to do</p>
                <p className="text-[13px] leading-relaxed text-metro-text-body">{c.act}</p>
              </div>
            </div>
          </section>
        ))}
      </div>
      <Procedure
        title={`move a project to ${VERSION}`}
        steps={[
          <>Before you upgrade, draw each of your pages: <InlineCode>htmlui.ps1 render page.html -o before.png --time 0.3</InlineCode>. The time lets transitions finish.</>,
          <>Change the end of the package URL to <InlineCode>#v{VERSION}</InlineCode>. The <DocLink to="getting-started">Git setting for SHA-256</DocLink> must be on.</>,
          <>Run <InlineCode>htmlui.ps1 check</InlineCode> on each page and fix what it prints.</>,
          <>Draw the pages again and compare the pictures. Look first at text fields, scrolling panels, faded panels and text with a shadow.</>,
          <>In Unity, go through the screens with a gamepad or the arrow keys alone.</>,
        ]}
        verify="no messages from check, and no difference in the pictures that you cannot explain with the list above."
      />

      <SectionHeader accent="#0078D7">All versions</SectionHeader>
      <Toc headings={TOC} />
      <MarkdownDoc raw={changelogRaw} />
    </div>
  );
}
