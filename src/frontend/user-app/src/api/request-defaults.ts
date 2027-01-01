import type { DefaultOptions } from "@tanstack/react-query";

/**
 * The defaults of every query and every call of the app. The query client of the app and the one of a component test
 * both take them from here, so a test runs with what the app runs with.
 *
 * - No query is repeated: the transport of the api module already repeats the requests that are safe to repeat, and a
 *   second layer would multiply the attempts.
 * - A request is sent also while the browser says that it has no connection. It then fails as any request without an
 *   answer does, and the page says so and offers to try again. The setting of the library would hold the request
 *   instead: the page would wait without an end, and a change would be sent by itself when the connection is back,
 *   maybe long after the press.
 * - A query that has no answer, or an old one, is asked again when the connection is back. The library does that by
 *   itself only for requests it may hold, so it is named here. A query of the api module switches it off.
 */
export const requestDefaults = {
  queries: { retry: false, networkMode: "always", refetchOnReconnect: true },
  mutations: { networkMode: "always" },
} as const satisfies DefaultOptions;
