import * as React from 'react';
import { Badge } from '@/components/ui/badge';
import { InlineCode, PageHeader, Procedure, SectionHeader, WrongRight } from '@/components/docs';
import { MarkdownDoc, Toc, tocFromMarkdown } from '@/components/markdown';
import changelogRaw from '@/content/changelog.md?raw';
import { VERSION } from '@/config/site';

const TOC = tocFromMarkdown(changelogRaw);

/** CHANGELOG.md rendered verbatim, synced at build time. */
export default function ChangelogPage() {
  const toc = TOC;
  return (
    <div>
      <PageHeader
        eyebrow="Project · Releases"
        title="Changelog"
        lead="What each version of HtmlUi contains — rendered from CHANGELOG.md in the repository root, synced at build. The current release is highlighted in the repository; here it is first."
        accent="#E81123"
      />
      <div className="mb-4 flex items-center gap-2">
        <Badge variant="blue">Current · v{VERSION}</Badge>
        <span className="font-mono text-[11px] text-metro-text-secondary">v{VERSION} — stale frames fixed, gradients kept, less restyle work</span>
      </div>
      <WrongRight
        pairs={[
          {
            title: 'Upgrading blind',
            wrong: <>Bumping the version and shipping — 0.1.2 moved <InlineCode>FormInput.Choose</InlineCode> behind <InlineCode>RadioGroup.Choose</InlineCode> and made <InlineCode>DrawBatch</InlineCode> a readonly struct; 0.1.3 changed what a repaint uploads.</>,
            right: <>Read the entry for your target version, retest exactly what it names, then run the pre-flight (<InlineCode>check</InlineCode> + renders + pad drive).</>,
          },
          {
            title: 'Skipping the second frame',
            wrong: <>Verifying a hover/transition/scroll change on the first frame only — the 0.1.2 stale-frame bug (same vertex counts, old picture) passed every single-frame check.</>,
            right: <>Change, update, change again, check. 0.1.3 keys the upload on <InlineCode>DisplayList.Version</InlineCode>; your retest must prove the second frame repainted.</>,
          },
        ]}
      />
      <SectionHeader accent="#0078D7">Upgrade, step by step</SectionHeader>
      <Procedure
        title="move to the current release safely"
        steps={[
          <>Read the entry below for the version you are moving <em>to</em> (and any in between). Note every “Fixed” that names a surface you ship (clip-path, borders, gradients, focus, fonts).</>,
          <>Bump the package reference, then run <InlineCode>htmlui.ps1 check</InlineCode> on every page. Warnings are not noise — CSS014 names partially applied values.</>,
          <>Re-render the states each fix touches: hover repaints and scrolling bars (0.1.3 stale frames), clip-path shapes on same-sized boxes, gradient focus moves (16 MB/page cache), multi-colour borders.</>,
          <>Drive every screen with arrows alone and confirm the longest texts still fit; run <InlineCode>Tools~/test.ps1</InlineCode> if you maintain engine code.</>,
        ]}
        verify={`check silent on every page, the named states repaint on the second frame, and pad-only reachability holds. Current: v${VERSION}.`}
      />
      <Toc headings={toc} />
      <MarkdownDoc raw={changelogRaw} />
    </div>
  );
}
