import * as React from 'react';
import { cn } from '@/lib/utils';

// Metro input (style guide §5.3): square, monospace data text, blue focus border.
function Input({ className, type, ...props }: React.ComponentProps<'input'>) {
  return (
    <input
      type={type}
      className={cn(
        'flex h-9 w-full rounded-[2px] border border-metro-input-border bg-metro-input-bg px-3 py-2 font-mono text-sm text-metro-text placeholder:text-metro-text-disabled transition-colors duration-150 focus:border-[#0078D7] focus:outline-none disabled:cursor-not-allowed disabled:opacity-50',
        className,
      )}
      {...props}
    />
  );
}

export { Input };
