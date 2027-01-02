/**
 * Writes a text as HTML into an element, once in each spelling.
 *
 * @param element - The element.
 * @param html - The text.
 */
export const writeHtml = (element: Element, html: string): void => {
  element.innerHTML = html;
  element.innerHTML += html;
  element.outerHTML = html;
  element["innerHTML"] = html;
  element["outerHTML"] = html;
  element.insertAdjacentHTML("beforeend", html);
  element["insertAdjacentHTML"]("beforeend", html);
};

/**
 * The props of an element with HTML in it, by name and in quotes.
 *
 * @param html - The text.
 * @returns Both spellings of the props.
 */
export const htmlProps = (html: string) => [
  { dangerouslySetInnerHTML: { __html: html } },
  { ["dangerouslySetInnerHTML"]: { __html: html } },
];

/**
 * Shows a text as HTML through the React prop.
 *
 * @param props - The text.
 * @returns The element with the HTML.
 */
export const RawHtml = ({ html }: { readonly html: string }) => <p dangerouslySetInnerHTML={{ __html: html }} />;
