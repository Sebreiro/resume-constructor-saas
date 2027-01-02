/**
 * The paths a return address may name as they are: every page of the app that a signed-in user may see, which is
 * every route but the three visitor pages, `/sign-in`, `/sign-up` and `/sign-up/google`, and the page of one resume,
 * which {@link resumePath} covers. A test compares the list with the routes of the router, so a new page is added here
 * or the test fails.
 */
export const returnPaths = [
  "/",
  "/terms",
  "/privacy",
  "/forgot-password",
  "/reset-password",
  "/verify-email",
  "/account",
  "/library",
  "/resumes",
] as const;

/**
 * A path the app may move to because of a return address.
 */
export type ReturnPath = (typeof returnPaths)[number];

/**
 * Where a return address leads: a route of the router, with the id of the resume for the page of one resume. It is
 * what a move of the router takes, and never a free address.
 */
export type ReturnTarget =
  { readonly to: ReturnPath } | { readonly to: "/resumes/$resumeId"; readonly params: { readonly resumeId: string } };

/**
 * Where the app goes when a return address is missing or is no page of the app: the list of the resumes. It is the
 * page after every sign-in, and after every sign-up that signs in. No other place of the code sets it.
 */
const defaultTarget: ReturnTarget = { to: "/resumes" };

/**
 * The path of the page of one resume, from its first to its last character: the id is made of lower-case hexadecimal
 * digits and hyphens only. It does not prove that there is such a resume; the page finds that out.
 */
const resumePath = /^\/resumes\/([0-9a-f-]+)$/u;

/**
 * Turns a return address into a target the app may move to. It is the only way a return address becomes a move. The
 * address comes from the address bar, so anybody who makes a link can write it. It is used only when it is exactly
 * one path of {@link returnPaths}, or the whole of it is the path of one resume. It is never parsed as an address, so
 * a value a browser reads as another site, such as `//host` or `/\host`, a full address, a path that climbs, a path
 * with a search value or a fragment, and a value that is no text all give `/resumes`.
 *
 * @param value - The return address, of any type.
 * @returns The target for a page of the app, else the one of `/resumes`.
 */
export const safeReturnTarget = (value: unknown): ReturnTarget => {
  const path = returnPaths.find((known) => known === value);
  if (path !== undefined) {
    return { to: path };
  }
  const resumeId = typeof value === "string" ? resumePath.exec(value)?.[1] : undefined;
  return resumeId === undefined ? defaultTarget : { to: "/resumes/$resumeId", params: { resumeId } };
};
