import type { ProblemCode, SignInMethodsResponseDto } from "@/api";
import type { GoogleResultCode } from "./google-result";
import type { SuccessKey } from "./use-form-request";

/**
 * A way in of an account, by the name of its member in the answer about the ways in.
 */
export type WayIn = keyof SignInMethodsResponseDto;

/**
 * What the message of a row of the section "Ways to sign in" says, as the key or the code its text comes from: the
 * result of a change, the code of a refusal, or the result of a trip to Google.
 */
export type RowClaim = SuccessKey | ProblemCode | GoogleResultCode;

const otherWayIn: Readonly<Record<WayIn, WayIn>> = { hasPassword: "hasGoogle", hasGoogle: "hasPassword" };

/**
 * When the text of a claim is true, for every claim that says something about the ways in the account has now. A new
 * text of a row that says such a thing gets its entry here. A claim with no entry, such as "too many attempts" or a
 * Google account that belongs to another account, is never untrue.
 */
const isTrueFor: Readonly<Partial<Record<RowClaim, (ways: SignInMethodsResponseDto, row: WayIn) => boolean>>> = {
  "waysIn.passwordAdded": ({ hasPassword }) => hasPassword,
  "waysIn.passwordRemoved": ({ hasPassword }) => !hasPassword,
  "waysIn.googleDisconnected": ({ hasGoogle }) => !hasGoogle,
  LastSignInMethod: (ways, row) => ways[row] && !ways[otherWayIn[row]],
  PasswordAlreadySet: ({ hasPassword }) => hasPassword,
  GoogleAlreadyConnected: ({ hasGoogle }) => hasGoogle,
  failed: ({ hasGoogle }) => !hasGoogle,
  connected: ({ hasGoogle }) => hasGoogle,
};

/**
 * Tells whether the message of a row says the opposite of the ways in the rows show, so that it has to leave.
 *
 * @param claim - What the message says; nothing for an empty message and for one that says nothing of the kind.
 * @param row - The way in of the row that holds the message.
 * @param ways - The ways in the rows show; nothing while they are not known, and then no message is untrue.
 * @returns Whether the message is untrue.
 */
export const contradictsWaysIn = (
  claim: RowClaim | undefined,
  row: WayIn,
  ways: SignInMethodsResponseDto | undefined,
): boolean => claim !== undefined && ways !== undefined && isTrueFor[claim]?.(ways, row) === false;
