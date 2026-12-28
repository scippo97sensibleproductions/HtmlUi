import { RouterProvider } from '@tanstack/react-router';
import { router } from './routing/router';

/** App entry: hands rendering to TanStack Router (hash history). The
 *  shell itself lives in the root route layout (routing/router.tsx). */
export default function App() {
  return <RouterProvider router={router} />;
}
