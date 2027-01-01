import { createMemoryHistory } from "@tanstack/react-router";
import { render } from "vitest-browser-react";
import { App } from "./app";
import { queryClient } from "./query-client";
import { router } from "./router";

/**
 * For component tests only. Opens the app at an address, as a load of the page does. The app's query client and
 * router are the only ones, so the cache is emptied and the router gets a history of its own before the app is
 * mounted, and the router is told to load it, because a router that was mounted before keeps the page it showed
 * last. A test names what the server answers before it calls this function.
 *
 * @param entries - The entries of the history; the app opens the last one.
 * @returns A promise that settles when the router has loaded the address.
 */
export const openAppAt = async (...entries: readonly string[]): Promise<void> => {
  queryClient.clear();
  router.update({ ...router.options, history: createMemoryHistory({ initialEntries: [...entries] }) });
  await render(<App />);
  await router.load();
};
