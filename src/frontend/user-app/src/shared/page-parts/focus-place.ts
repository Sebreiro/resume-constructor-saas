/**
 * Tells whether keyboard focus may be moved from where it is: it is inside one of the parts, or it is nowhere, as after
 * an element with focus left the page. Focus in any other place was put there by the user, and it stays.
 *
 * @param parts - The parts the user is asked about; one that is not on the page is `null`.
 * @returns Whether focus is in one of them or nowhere.
 */
export const isFocusWith = (...parts: readonly (Element | null)[]): boolean => {
  const focused = document.activeElement;
  return focused === null || focused === document.body || parts.some((part) => part?.contains(focused) === true);
};
