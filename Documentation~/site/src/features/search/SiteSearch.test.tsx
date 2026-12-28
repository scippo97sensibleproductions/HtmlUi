// @vitest-environment jsdom
import { describe, expect, it } from 'vitest';
import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import {
  createHashHistory,
  createRootRoute,
  createRouter,
  RouterProvider,
} from '@tanstack/react-router';
import { SiteSearch } from './SiteSearch';

/** Minimal real router so useNavigate works (no mocking). */
function renderWithRouter() {
  const rootRoute = createRootRoute({ component: SiteSearch });
  const router = createRouter({ routeTree: rootRoute, history: createHashHistory() });
  return render(<RouterProvider router={router} />);
}

describe('SiteSearch', () => {
  it('shows results for a matching query', async () => {
    const user = userEvent.setup();
    renderWithRouter();
    const input = await screen.findByLabelText('Search documentation');
    await user.type(input, 'texture');
    expect(await screen.findByText('Buttons & textures')).toBeInTheDocument();
  });

  it('closes the dropdown on Escape and clears the query', async () => {
    const user = userEvent.setup();
    renderWithRouter();
    const input = await screen.findByLabelText('Search documentation');
    await user.type(input, 'texture');
    expect(await screen.findByText('Buttons & textures')).toBeInTheDocument();
    await user.keyboard('{Escape}');
    expect(screen.queryByText('Buttons & textures')).not.toBeInTheDocument();
    expect(input).toHaveValue('');
  });

  it('closes the dropdown on outside click', async () => {
    const user = userEvent.setup();
    renderWithRouter();
    const input = await screen.findByLabelText('Search documentation');
    await user.type(input, 'texture');
    expect(await screen.findByText('Buttons & textures')).toBeInTheDocument();
    await user.click(document.body);
    expect(screen.queryByText('Buttons & textures')).not.toBeInTheDocument();
  });

  it('navigates results with the keyboard', async () => {
    const user = userEvent.setup();
    renderWithRouter();
    const input = await screen.findByLabelText('Search documentation');
    await user.type(input, 'layout');
    expect(await screen.findByText('Layout')).toBeInTheDocument();
    await user.keyboard('{ArrowDown}{Enter}');
    expect(location.hash).toContain('layout');
  });
});
