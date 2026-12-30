import { queryOptions } from "@tanstack/react-query";
import {
  getGetServiceStatusQueryKey,
  getGetServiceStatusQueryOptions,
} from "./generated/endpoints/service-status/service-status";
import type { ServiceStatusResponseDto } from "./generated/model/service-status-response-dto.zod";

/**
 * The query options for the `getServiceStatus` operation, for `useQuery(serviceStatusQueryOptions())`. The operation
 * has no parameter, so the options are the generated options and key alone. The query function sends the request
 * through the api module's mutator, so the data is the validated status body, with the status `Ready` or `NotReady`,
 * and the error is one of the api module's errors.
 *
 * @returns The query key, the query function and the defaults of the generated client.
 */
export const serviceStatusQueryOptions = () =>
  queryOptions({
    ...getGetServiceStatusQueryOptions<ServiceStatusResponseDto, Error>(),
    queryKey: getGetServiceStatusQueryKey(),
  });
