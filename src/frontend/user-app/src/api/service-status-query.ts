import { queryOptions } from "@tanstack/react-query";
import {
  getGetServiceStatusQueryKey,
  getGetServiceStatusQueryOptions,
} from "./generated/endpoints/service-status/service-status";
import type { ServiceStatusResponseDto } from "./generated/model/service-status-response-dto.zod";

/**
 * The query options for the `getServiceStatus` operation, for `useQuery(serviceStatusQueryOptions())`. The operation
 * has no parameter, so the options are the generated options and key and two refetch settings. The query function
 * sends the request through the api module's mutator, so the data is the validated status body, with the status
 * `Ready` or `NotReady`, and the error is one of the api module's errors. The status is asked when a screen opens
 * and when the screen asks again, never by itself: the refetch on window focus and the refetch on reconnect are off.
 *
 * @returns The query key, the query function, the defaults of the generated client and the two refetch settings.
 */
export const serviceStatusQueryOptions = () =>
  queryOptions({
    ...getGetServiceStatusQueryOptions<ServiceStatusResponseDto, Error>(),
    queryKey: getGetServiceStatusQueryKey(),
    refetchOnWindowFocus: false,
    refetchOnReconnect: false,
  });
