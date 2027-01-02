import "@/shared/testing";

/**
 * Writes HTML into an element, which no file of the app may do.
 *
 * @param element - The element.
 */
export const empty = (element: Element): void => {
  element.innerHTML = "";
};
