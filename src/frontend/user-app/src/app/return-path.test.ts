import { expect, test } from "vitest";
import { returnPaths, safeReturnTarget } from "./return-path";
import { router } from "./router";

/**
 * The three pages a signed-in user is sent away from, so they are no return address.
 */
const visitorOnlyPaths = ["/sign-in", "/sign-up", "/sign-up/google"];

/**
 * The path of the page of one resume, as the router writes it. The list leaves it out, because a pattern covers it.
 */
const resumeRoutePath = "/resumes/$resumeId";

const inOrder = (paths: readonly string[]): readonly string[] => [...paths].sort();

test.for(["/account", "/library", "/", "/terms", "/resumes"])(
  "a page of the app is the target as it is: %s",
  (path) => {
    expect(safeReturnTarget(path)).toEqual({ to: path });
  },
);

test.for(["0d5b8a71-3c2e-4f90-b6a4-7e1f2c9d8a03", "abc", "7"])(
  "the path of one resume gives the route of a resume and the id: %s",
  (resumeId) => {
    expect(safeReturnTarget(`/resumes/${resumeId}`)).toEqual({ to: resumeRoutePath, params: { resumeId } });
  },
);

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
  { name: "the list of the resumes with a slash at its end", value: "/resumes/" },
  { name: "a path under a resume", value: "/resumes/a/b" },
  { name: "a resume with a slash at its end", value: "/resumes/abc/" },
  { name: "a path that climbs from a resume", value: "/resumes/abc/../x" },
  { name: "a path that climbs in the place of an id", value: "/resumes/.." },
  { name: "a resume with a search value", value: "/resumes/a?x" },
  { name: "a resume with a fragment", value: "/resumes/a#b" },
  { name: "a resume in upper-case letters", value: "/resumes/ABC" },
  { name: "a resume with a letter that is no digit", value: "/resumes/xyz" },
  { name: "a resume with an encoded slash", value: "/resumes/a%2Fb" },
  { name: "a resume on another site after two slashes", value: "//host/resumes/a" },
  { name: "a resume in a full address", value: "https://host/resumes/a" },
  { name: "a resume in a full address of the app", value: `${window.location.origin}/resumes/a` },
  { name: "a resume with a line break after it", value: "/resumes/a\n" },
  { name: "a resume with a line before it", value: "x\n/resumes/a" },
  { name: "the route of a resume as the router writes it", value: resumeRoutePath },
  { name: "a number", value: 7 },
  { name: "an object", value: { toString: () => "/terms" } },
  { name: "a list with a page", value: ["/terms"] },
  { name: "a list with a resume", value: ["/resumes/a"] },
])("everything else gives /resumes: $name", ({ value }) => {
  expect(safeReturnTarget(value)).toEqual({ to: "/resumes" });
});

test("the list and the router agree: the list holds every route but the visitor pages and the page of a resume", () => {
  const routePaths = Object.keys(router.routesByPath);
  const pathsOutsideTheList = [...visitorOnlyPaths, resumeRoutePath];

  expect(returnPaths.filter((path) => !routePaths.includes(path))).toEqual([]);
  expect(inOrder(returnPaths)).toEqual(inOrder(routePaths.filter((path) => !pathsOutsideTheList.includes(path))));
  expect(routePaths).toEqual(expect.arrayContaining(pathsOutsideTheList));
});
