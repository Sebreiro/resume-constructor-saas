import { queryOptions } from "@tanstack/react-query";
import { getGetSampleGreetingQueryKey, getGetSampleGreetingQueryOptions } from "./generated/endpoints/sample/sample";
import type { SampleGreetingResponse } from "./generated/model/sample-greeting-response.zod";
import { encodePathSegment } from "./path-segment";

/**
 * The input of the sample greeting query.
 */
export interface SampleGreetingQueryInput {
  /** The name to greet, as the user typed it; it is URL-encoded before it reaches the request path. */
  name: string;
}

/**
 * The query options for the fake `getSampleGreeting` operation, for `useQuery(sampleGreetingQueryOptions(...))`.
 * The name is encoded with {@link encodePathSegment}, because the generated URL builder puts it into the path as it
 * is; a name that is empty, `.` or `..` is rejected. The query function sends the request through the api module's
 * mutator, so the data is the validated greeting and the error is one of the api module's errors.
 *
 * @param input - The name to greet.
 * @returns The query key, the query function and the defaults of the generated client.
 * @throws RangeError when the name is empty, `.` or `..`, which no encoding keeps in the path.
 */
export const sampleGreetingQueryOptions = ({ name }: SampleGreetingQueryInput) => {
  const encodedName = encodePathSegment(name);
  return queryOptions({
    ...getGetSampleGreetingQueryOptions<SampleGreetingResponse, Error>(encodedName),
    queryKey: getGetSampleGreetingQueryKey(encodedName),
  });
};
