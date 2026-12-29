export interface ApiMember {
  /** C# as you would write it: a signature or a call. */
  code: string;
  meaning: string;
  /** Version that added the member, shown as a tag. */
  since?: string;
}

/** Member list of one type: signature on the left, meaning on the right, stacked on narrow screens. */
export function ApiMembers({ members }: { members: readonly ApiMember[] }) {
  return (
    <dl className="my-4 border border-metro-border bg-metro-card">
      {members.map((m) => (
        <div key={m.code} className="grid gap-x-5 gap-y-1 border-b border-metro-border-subtle px-3 py-2.5 last:border-b-0 md:grid-cols-[minmax(0,5fr)_minmax(0,6fr)]">
          <dt className="font-mono text-[12.5px] leading-relaxed text-metro-text [overflow-wrap:anywhere]">
            {m.code}
            {m.since && <span className="ml-2 inline-block bg-[#107C10] px-1.5 font-sans text-[10px] font-bold text-white">new in {m.since}</span>}
          </dt>
          <dd className="text-[13px] leading-relaxed text-metro-text-body">{m.meaning}</dd>
        </div>
      ))}
    </dl>
  );
}
