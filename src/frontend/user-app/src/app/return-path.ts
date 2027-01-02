/**
 * The paths a return address may name: every page of the app that a signed-in user may see, which is every route
 * but the three visitor pages, `/sign-in`, `/sign-up` and `/sign-up/google`. A test compares the list with the routes
 * of the router, so a new page is added here or the test fails.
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
] as const;

/**
 * A path the app may move to because of a return address.
 */
export type ReturnPath = (typeof returnPaths)[number];

/**
 * Where the app goes when a return address is missing or is no page of the list.
 */
const accountPath: ReturnPath = "/account";

/**
 * Turns a return address into a path the app may move to. It is the only way a return address becomes a move. The
 * address comes from the address bar, so anybody who makes a link can write it. It is used only when it is exactly
 * one path of {@link returnPaths}: the value is compared by equality and never parsed, so a value a browser reads as
 * another site, such as `//host` or `/\host`, a full address, a path with a search value or a fragment, and a value
 * that is no text all give `/account`.
 *
 * @param value - The return address, of any type.
 * @returns The value when it is a path of the list, else `/account`.
 */
export const safeReturnPath = (value: unknown): ReturnPath => returnPaths.find((path) => path === value) ?? accountPath;
