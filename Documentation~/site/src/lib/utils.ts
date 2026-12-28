import { clsx, type ClassValue } from 'clsx';
import { twMerge } from 'tailwind-merge';

/** Merge class names, resolving Tailwind conflicts. The only export of
 *  lib/utils — site constants live in config/site.ts. */
export function cn(...inputs: ClassValue[]) {
  return twMerge(clsx(inputs));
}
