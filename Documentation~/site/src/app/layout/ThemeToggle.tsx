import * as React from 'react';
import { Moon, Sun } from 'lucide-react';
import { Button } from '@/components/ui/button';

/** Light/dark toggle. State is the resolved theme; the inline script in
 *  index.html applies the persisted/OS preference before first paint,
 *  so the lazy initializer here never causes a flash mismatch. */
export function ThemeToggle() {
  const [light, setLight] = React.useState(() => document.documentElement.dataset.theme === 'light');
  const toggle = () => {
    const next = !light;
    document.documentElement.dataset.theme = next ? 'light' : 'dark';
    try { localStorage.setItem('htmlui-theme', next ? 'light' : 'dark'); } catch { /* storage unavailable */ }
    setLight(next);
  };
  return (
    <Button variant="ghost" size="icon" onClick={toggle}
      aria-label={light ? 'Switch to dark mode' : 'Switch to light mode'}
      title={light ? 'Switch to dark mode' : 'Switch to light mode'}>
      {light ? <Moon size={18} strokeWidth={1.5} /> : <Sun size={18} strokeWidth={1.5} />}
    </Button>
  );
}
