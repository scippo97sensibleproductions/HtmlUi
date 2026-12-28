import * as React from 'react';
import * as SliderPrimitive from '@radix-ui/react-slider';
import { cn } from '@/lib/utils';

// Flat track + square thumb, no shadow (mirrors the HtmlUi range styling).
function Slider({ className, ...props }: React.ComponentProps<typeof SliderPrimitive.Root>) {
  return (
    <SliderPrimitive.Root
      className={cn('relative flex w-full touch-none select-none items-center', className)}
      {...props}
    >
      <SliderPrimitive.Track className="relative h-1 w-full grow bg-metro-border">
        <SliderPrimitive.Range className="absolute h-full bg-[#0078D7]" />
      </SliderPrimitive.Track>
      <SliderPrimitive.Thumb className="block size-4 rounded-none border border-metro-text bg-metro-surface transition-colors focus-visible:outline-none focus-visible:bg-[#0078D7] disabled:opacity-50" />
    </SliderPrimitive.Root>
  );
}

export { Slider };
