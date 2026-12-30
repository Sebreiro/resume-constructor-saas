import { QueryClientProvider } from "@tanstack/react-query";
import { RouterProvider } from "@tanstack/react-router";
import { I18nProvider } from "@/shared/i18n";
import { queryClient } from "./query-client";
import { router } from "./router";

/**
 * The app's root component: provides the TanStack Query client and the interface texts, and renders the router. The
 * translation instance is started before the first render, by `main.tsx` in the app and by the setup file in
 * component tests.
 *
 * @returns The query client provider and the translation provider around the router.
 */
export const App = () => (
  <QueryClientProvider client={queryClient}>
    <I18nProvider>
      <RouterProvider router={router} />
    </I18nProvider>
  </QueryClientProvider>
);
