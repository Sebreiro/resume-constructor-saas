/**
 * Encodes one value for a URL path segment with `encodeURIComponent`. That leaves `.` as it is, and the URL parser
 * resolves the segments `.` and `..`, and their percent-encoded forms such as `%2E%2E`, as dot segments, so a request
 * for the value `..` would reach another path. No encoding carries such a value through the parser, so a value that
 * is empty, `.` or `..` is rejected. Every path parameter of the api module goes through this function.
 *
 * @param value - The value, as the user typed it.
 * @returns The encoded path segment.
 * @throws RangeError when the value is empty, `.` or `..`.
 */
export const encodePathSegment = (value: string): string => {
  if (value === "" || value === "." || value === "..") {
    throw new RangeError(`"${value}" cannot be a URL path segment: the URL parser would resolve it to another path.`);
  }
  return encodeURIComponent(value);
};
