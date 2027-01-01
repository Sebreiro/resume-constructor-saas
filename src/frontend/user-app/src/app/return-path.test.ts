import { expect, test } from "vitest";
import { returnPaths, safeReturnPath } from "./return-path";
import { router } from "./router";

/**
 * The three pages a signed-in user is sent away from, so they are no return address.
 */
const visitorOnlyPaths = ["/sign-in", "/sign-up", "/sign-up/google"];

const inOrder = (paths: readonly string[]): readonly string[] => [...paths].sort();

test.for(["/account", "/", "/terms"])("a page of the app is returned as it is: %s", (path) => {
  expect(safeReturnPath(path)).toBe(path);
});

test.for([
  { name: "a missing value", value: undefined },
  { name: "nothing", value: null },
  { name: "an empty text", value: "" },
  { name: "a backslash after the slash", value: "/\\host" },
  { name: "two slashes", value: "//host" },
  { name: "a full address", value: "https://host/account" },
  { name: "a full address of the app", value: `${window.location.origin}/account` },
  { name: "a path that climbs", value: "/account/../x" },
  { name: "a page with a search value", value: "/account?x=1" },
  { name: "a page with a fragment", value: "/account#x" },
  { name: "a page with a slash at its end", value: "/terms/" },
  { name: "a page in other letters", value: "/Terms" },
  { name: "a page with a blank before it", value: " /terms" },
  { name: "an unknown path", value: "/unknown" },
  { name: "the sign-in page", value: "/sign-in" },
  { name: "the sign-up page", value: "/sign-up" },
  { name: "the consent page of a Google sign-up", value: "/sign-up/google" },
  { name: "a number", value: 7 },
  { name: "an object", value: { toString: () => "/terms" } },
  { name: "a list with a page", value: ["/terms"] },
])("everything else gives /account: $name", ({ value }) => {
  expect(safeReturnPath(value)).toBe("/account");
});

test("the list and the router agree: the list holds every route but the three visitor pages, and no other path", () => {
  const routePaths = Object.keys(router.routesByPath);

  expect(returnPaths.filter((path) => !routePaths.includes(path))).toEqual([]);
  expect(inOrder(returnPaths)).toEqual(inOrder(routePaths.filter((path) => !visitorOnlyPaths.includes(path))));
  expect(routePaths).toEqual(expect.arrayContaining(visitorOnlyPaths));
});
