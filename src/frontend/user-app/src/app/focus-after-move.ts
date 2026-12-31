import type { AnyRouter } from "@tanstack/react-router";

/**
 * Starts the rule that puts keyboard focus on the title after a move. It does nothing until the rule is built.
 *
 * @param router - The router whose moves the rule follows.
 * @returns A function that ends the rule.
 */
export const startFocusAfterMove = (router: AnyRouter): (() => void) => router.subscribe("onResolved", () => undefined);
