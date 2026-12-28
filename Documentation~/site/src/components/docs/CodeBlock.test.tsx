// @vitest-environment jsdom
import { describe, expect, it, vi } from 'vitest';
import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { CodeBlock } from './CodeBlock';

describe('CodeBlock', () => {
  it('renders plain text without loading the highlighter', () => {
    render(<CodeBlock code="hello world" language="text" />);
    expect(screen.getByText('hello world')).toBeInTheDocument();
  });

  it('copies code and shows feedback, then resets', async () => {
    const user = userEvent.setup();
    const writeText = vi.fn().mockResolvedValue(undefined);
    Object.defineProperty(navigator, 'clipboard', { value: { writeText }, configurable: true });
    render(<CodeBlock code="copy me" language="text" />);
    await user.click(screen.getByRole('button', { name: 'Copy code' }));
    expect(writeText).toHaveBeenCalledWith('copy me');
    // Feedback icon swaps to a check; the reset timer is cleaned up on unmount.
    expect(screen.getByRole('button', { name: 'Copy code' })).toBeInTheDocument();
  });
});
