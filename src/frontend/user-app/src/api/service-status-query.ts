import { queryOptions } from "@tanstack/react-query";

/**
 * A skeleton, so the tests of the status query load and fail on their own assertions: it sends no request and
 * resolves a body that is not a service status. The next commit builds it on the generated client.
 *
 * @returns Query options that ask nothing.
 */
export const serviceStatusQueryOptions = () =>
  queryOptions({
    queryKey: ["service-status-not-built"],
    queryFn: () => Promise.resolve({ status: "NotBuilt" }),
  });
