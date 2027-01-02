import { mockedSession } from "./account-mock-scenarios";
import type { AccountSessionMock, RefusingAnswer } from "./account-mock-scenarios";
import type { LibraryResponseDto } from "./generated/model/library-response-dto.zod";
import { mockEmptyLibrary } from "./library-mock-fixtures";

/**
 * For component tests only. What the route of the library answers a signed-in session.
 *
 * - `empty` answers a library with no profile and no item, whose id is the one of the account of the session:
 *   `mockEmptyLibrary` for the `signed-in` session, and the same with another id for the second account.
 * - A library answers that library. `mockFilledLibrary` is one with an item of every kind.
 * - `loading` holds the request until `releaseHeldLibraryRequests` runs or the mocks are reset, and then answers as
 *   `empty` does for the session of the moment the request arrived.
 * - The object form holds the request in the same way and then answers its library, for a test of an answer that
 *   arrives late.
 * - `failed`, `offline`, `invalid-response`, a problem code and a list of field errors answer as they do for an
 *   account call.
 */
export type LibraryMockAnswer =
  "empty" | "loading" | LibraryResponseDto | { readonly late: LibraryResponseDto } | RefusingAnswer;

/**
 * The id of the library of the second account, the `signed-in-as-another` session.
 */
const anotherLibraryId = "01980000-0000-7000-8000-000000000002";

/**
 * What the route of the library answers at the start and after every reset.
 */
export const firstLibraryAnswer = "empty";

let answerNow: LibraryMockAnswer = firstLibraryAnswer;

/**
 * Gives what the route of the library answers now.
 */
export const libraryAnswerNow = (): LibraryMockAnswer => answerNow;

/**
 * Sets what the route of the library answers from now on.
 *
 * @param answer - The answer. A library is also what the calls change.
 */
export const setLibraryAnswer = (answer: LibraryMockAnswer): void => {
  answerNow = answer;
};

/**
 * Tells whether an answer is a library.
 */
export const isLibrary = (answer: LibraryMockAnswer): answer is LibraryResponseDto =>
  typeof answer === "object" && "libraryId" in answer;

/**
 * Tells whether an answer arrives late, after the test lets it go.
 */
export const isLate = <Late>(answer: Late): answer is Extract<Late, { readonly late: unknown }> =>
  typeof answer === "object" && answer !== null && "late" in answer;

const emptyLibraryOf = (session: AccountSessionMock): LibraryResponseDto =>
  session === "signed-in-as-another" ? { ...mockEmptyLibrary, libraryId: anotherLibraryId } : mockEmptyLibrary;

/**
 * Reads the library an answer stands for.
 *
 * @param answer - What the mock answers.
 * @param session - The session of the request.
 * @returns The library, or the answer itself when it is no success.
 */
export const libraryOf = (
  answer: LibraryMockAnswer,
  session: AccountSessionMock,
): LibraryResponseDto | RefusingAnswer => {
  if (answer === "empty" || answer === "loading") {
    return emptyLibraryOf(session);
  }
  return isLate(answer) ? answer.late : answer;
};

/**
 * Gives the library the calls of the session change.
 *
 * @returns The library; nothing while the mock names a failure or a held answer for the route, which stays in place.
 */
export const storedLibrary = (): LibraryResponseDto | undefined => {
  const library = answerNow === "empty" ? emptyLibraryOf(mockedSession()) : answerNow;
  return isLibrary(library) ? library : undefined;
};
