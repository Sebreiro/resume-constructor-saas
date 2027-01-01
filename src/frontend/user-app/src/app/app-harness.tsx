import { createMemoryHistory } from "@tanstack/react-router";
import { onTestFinished, vi } from "vitest";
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

/**
 * For component tests only. Holds every answer of one path from now on, until the test lets it through. An answer is
 * the one the server gave when the request arrived.
 *
 * @param route - The path.
 * @returns The count of the answers that were held, and the function that lets them through.
 */
export const holdAnswersOf = (route: string) => {
  const send = window.fetch.bind(window);
  const held: (() => void)[] = [];
  const spy = vi.spyOn(window, "fetch").mockImplementation(async (input, init) => {
    const answer = await send(input, init);
    if (input instanceof Request && new URL(input.url).pathname === route) {
      await new Promise<void>((letThrough) => {
        held.push(letThrough);
      });
    }
    return answer;
  });
  onTestFinished(() => {
    spy.mockRestore();
  });

  return {
    heldCount: () => held.length,
    letThrough: () => {
      held.forEach((letOne) => {
        letOne();
      });
    },
  };
};

/**
 * For component tests only. Counts the requests the app sends to one path from now on. Each request is answered as
 * before.
 *
 * @param route - The path.
 * @returns A function that reads the count.
 */
export const countRequestsTo = (route: string): (() => number) => {
  const spy = vi.spyOn(window, "fetch");
  onTestFinished(() => {
    spy.mockRestore();
  });

  return () =>
    spy.mock.calls.filter(([input]) => input instanceof Request && new URL(input.url).pathname === route).length;
};
