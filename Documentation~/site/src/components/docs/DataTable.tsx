import { cn } from '@/lib/utils';

export interface DataTableProps {
  head: string[];
  rows: string[][];
  numericCols?: number[];
}

/* Flat bordered table; numbers right-aligned monospace (style guide §3.4). */
export function DataTable({ head, rows, numericCols = [] }: DataTableProps) {
  return (
    <div className="my-4 overflow-x-auto border border-metro-border">
      <table className="w-full border-collapse text-left text-[13px]">
        <thead>
          <tr className="bg-metro-sidebar">
            {head.map((h, i) => (
              <th key={i} className={cn('px-3 py-2 text-[11px] font-bold uppercase tracking-wider text-metro-text', numericCols.includes(i) && 'text-right')}>{h}</th>
            ))}
          </tr>
        </thead>
        <tbody>
          {rows.map((row, r) => (
            <tr key={r} className="border-t border-metro-border-subtle bg-metro-card">
              {row.map((cell, c) => (
                <td key={c} className={cn('px-3 py-2 align-top text-metro-text-body', numericCols.includes(c) ? 'text-right font-mono' : '')}>{cell}</td>
              ))}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
