/**
 * Writes a text as HTML into an element of the shared i18n module, which has no exception for it.
 *
 * @param element - The element.
 * @param html - The text.
 */
export const writeHtml = (element: Element, html: string): void => {
  element.innerHTML = html;
};
