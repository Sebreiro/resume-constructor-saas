import { QueryClientProvider } from "@tanstack/react-query";
import { RouterProvider } from "@tanstack/react-router";
import { useEffect } from "react";
import { I18nProvider } from "@/shared/i18n";
import { startFocusAfterMove } from "./focus-after-move";
import { startFreshAfterReturn } from "./fresh-after-return";
import { queryClient } from "./query-client";
import { router } from "./router";

/**
 * Runs the focus rule of `focus-after-move.ts` on the app's router while it is mounted: the rule is started once in
 * an effect and ended on unmount. It shows nothing.
 *
 * @returns Nothing to render.
 */
const FocusAfterMove = () => {
  useEffect(() => startFocusAfterMove(router), []);

  return null;
};

/**
 * Runs the rule of `fresh-after-return.ts` on the app's query client while it is mounted, as {@link FocusAfterMove}
 * runs the focus rule. It shows nothing.
 *
 * @returns Nothing to render.
 */
const FreshAfterReturn = () => {
  useEffect(() => startFreshAfterReturn(queryClient), []);

  return null;
};

/**
 * The app's root component: provides the TanStack Query client and the interface texts, and renders the router. The
 * translation instance is started before the first render, by `main.tsx` in the app and by the setup file in
 * component tests. Beside the router it mounts two rules: the focus rule, so after a move the user started, keyboard
 * focus is on the title of the new screen, and the rule that asks the server again when the browser shows a page it
 * kept.
 *
 * @returns The query client provider and the translation provider around the two rules and the router.
 */
export const App = () => (
  <QueryClientProvider client={queryClient}>
    <I18nProvider>
      <FocusAfterMove />
      <FreshAfterReturn />
      <RouterProvider router={router} />
    </I18nProvider>
  </QueryClientProvider>
);
