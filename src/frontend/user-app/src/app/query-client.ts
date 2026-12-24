import { QueryClient } from "@tanstack/react-query";

/**
 * The app's one TanStack Query client. Queries do not retry, because the api module's ky transport already retries
 * the requests that are safe to repeat; a second retry layer would multiply the attempts.
 */
export const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      retry: false,
    },
  },
});
