import { cva } from 'class-variance-authority';

/** Badge variant definitions, kept separate from the component so the
 *  component file exports only the component (react-refresh rule). */
export const badgeVariants = cva(
  'inline-flex items-center gap-1 rounded-none px-2 py-1 text-[9px] font-bold uppercase tracking-wider text-white [&_svg]:size-3',
  {
    variants: {
      variant: {
        blue: 'bg-[#0078D7]',
        teal: 'bg-[#00A5A5]',
        purple: 'bg-[#6B2C91]',
        orange: 'bg-[#D83B01]',
        green: 'bg-[#107C10]',
        red: 'bg-[#E81123]',
        yellow: 'bg-[#FFB900] text-black',
        neutral: 'bg-metro-border text-metro-text-secondary',
        outline: 'border border-metro-input-border bg-transparent text-metro-text-secondary',
      },
    },
    defaultVariants: { variant: 'neutral' },
  },
);
