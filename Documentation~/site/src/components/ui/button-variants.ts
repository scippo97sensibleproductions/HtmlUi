import { cva } from 'class-variance-authority';

/** Button variant definitions, kept separate from the component so the
 *  component file exports only the component (react-refresh rule). */
export const buttonVariants = cva(
  'inline-flex items-center justify-center gap-2 whitespace-nowrap rounded-[2px] text-[13px] font-bold uppercase tracking-wider transition-colors duration-150 focus-visible:outline-none focus-visible:shadow-[inset_0_0_0_2px_#0078D7] disabled:pointer-events-none disabled:opacity-50 [&_svg]:size-4 [&_svg]:shrink-0',
  {
    variants: {
      variant: {
        // The one sanctioned gradient (style guide §2.4).
        primary: 'metro-btn-primary-gradient text-white hover:bg-[#006CBE]',
        secondary: 'border border-metro-input-border bg-transparent text-metro-text-secondary hover:bg-metro-card-hover hover:text-metro-text',
        danger: 'bg-[#E81123] text-white hover:bg-[#C50F1F]',
        ghost: 'text-metro-text-secondary hover:bg-metro-card-hover hover:text-metro-text',
      },
      size: {
        default: 'h-9 px-4',
        sm: 'h-8 px-3 text-[11px]',
        icon: 'size-8 p-0',
      },
    },
    defaultVariants: { variant: 'primary', size: 'default' },
  },
);
