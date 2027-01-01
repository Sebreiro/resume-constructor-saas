/**
 * Keeps an open form or question where it is on the screen through one step that changes what stands above it. It is
 * measured before the step, and after it the page is scrolled by the height that came or went. A page that is too short
 * to scroll that far lets it move, and nothing open needs nothing kept.
 *
 * @param element - The form or the question; nothing while none is open.
 * @returns The function that scrolls the page. It runs after the step, before the browser paints.
 */
export const keepFormInPlace = (element: Element | null | undefined): (() => void) => {
  const before = element?.getBoundingClientRect().top;

  return () => {
    if (element?.isConnected === true && before !== undefined) {
      window.scrollBy({ top: element.getBoundingClientRect().top - before, behavior: "instant" });
    }
  };
};
