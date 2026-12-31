/**
 * The paths a return address may name. The list is empty until the rule is built.
 */
export const returnPaths: readonly string[] = [];

/**
 * Turns a return address into a path of the app. It gives nothing until the rule is built.
 *
 * @param value - The return address, of any type.
 * @returns An empty text.
 */
export const safeReturnPath = (value: unknown): string => String(value).slice(0, 0);
