import { expect, test } from "vitest";
import { contradictsWaysIn } from "./ways-in-claims";
import type { RowClaim, WayIn } from "./ways-in-claims";

const states = ["passwordAlone", "googleAlone", "both"] as const;

/**
 * Names the states of the account in which a message of a row has to leave.
 *
 * @param claim - What the message says.
 * @param row - The way in of the row.
 * @returns The names of the states, in the order of {@link states}.
 */
const untrueFor = (claim: RowClaim | undefined, row: WayIn): readonly string[] =>
  states.filter((state) =>
    contradictsWaysIn(claim, row, { hasPassword: state !== "googleAlone", hasGoogle: state !== "passwordAlone" }),
  );

test.for<{ claim: RowClaim; row: WayIn; untrue: readonly (typeof states)[number][] }>([
  { claim: "waysIn.passwordAdded", row: "hasPassword", untrue: ["googleAlone"] },
  { claim: "waysIn.passwordRemoved", row: "hasPassword", untrue: ["passwordAlone", "both"] },
  { claim: "PasswordAlreadySet", row: "hasPassword", untrue: ["googleAlone"] },
  { claim: "LastSignInMethod", row: "hasPassword", untrue: ["googleAlone", "both"] },
  { claim: "LastSignInMethod", row: "hasGoogle", untrue: ["passwordAlone", "both"] },
  { claim: "waysIn.googleDisconnected", row: "hasGoogle", untrue: ["googleAlone", "both"] },
  { claim: "GoogleAlreadyConnected", row: "hasGoogle", untrue: ["passwordAlone"] },
  { claim: "failed", row: "hasGoogle", untrue: ["googleAlone", "both"] },
  { claim: "connected", row: "hasGoogle", untrue: ["passwordAlone"] },
])("the message $claim of the row $row is untrue for the ways in $untrue", ({ claim, row, untrue }) => {
  expect(untrueFor(claim, row)).toEqual(untrue);
});

test.for<RowClaim>(["RateLimited", "google-in-use", "cancelled"])(
  "the message %s says nothing about the ways in and never leaves for them",
  (claim) => {
    expect(untrueFor(claim, "hasGoogle")).toEqual([]);
  },
);

test("with no message, and while the ways in are not known, nothing is untrue", () => {
  expect(untrueFor(undefined, "hasPassword")).toEqual([]);
  expect(contradictsWaysIn("waysIn.passwordAdded", "hasPassword", undefined)).toBe(false);
});
