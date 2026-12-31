import { expect, test } from "vitest";
import { ApiHttpError } from "./errors";

test("an HTTP error takes the code of its problem", () => {
  const error = new ApiHttpError(401, { code: "InvalidCredentials", traceId: "00-trace-01" });

  expect(error.code).toBe("InvalidCredentials");
});

test("an HTTP error takes the field errors of its problem, with the limit when the server sent one", () => {
  const error = new ApiHttpError(400, {
    code: "ValidationFailed",
    errors: [
      { field: "email", code: "InvalidEmail" },
      { field: "password", code: "TooShort", limit: 12 },
      { field: "language", code: "Required", limit: null },
    ],
  });

  expect(error.fieldErrors).toStrictEqual([
    { field: "email", code: "InvalidEmail" },
    { field: "password", code: "TooShort", limit: 12 },
    { field: "language", code: "Required" },
  ]);
});

test("an HTTP error without a problem has no code and no field errors", () => {
  const withoutBody = new ApiHttpError(500, undefined);
  const withoutCodes = new ApiHttpError(503, { title: "The status service is busy", traceId: "00-trace-01" });

  expect(withoutBody.code).toBeUndefined();
  expect(withoutBody.fieldErrors).toStrictEqual([]);
  expect(withoutCodes.code).toBeUndefined();
  expect(withoutCodes.fieldErrors).toStrictEqual([]);
});
