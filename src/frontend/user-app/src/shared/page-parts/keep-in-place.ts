/**
 * Keeps an element, such as an open form or a pressed button, where it is on the screen through one step that changes
 * what stands above it. It is measured before the step, and after it the page is scrolled by the height that came or
 * went. A page that is too short to scroll that far lets it move.
 *
 * @param element - The element to keep; nothing when there is none, and then nothing is scrolled.
 * @returns The function that scrolls the page. It runs after the step, before the browser paints.
 */
export const keepInPlace = (element: Element | null | undefined): (() => void) => {
  const before = element?.getBoundingClientRect().top;

  return () => {
    if (element?.isConnected === true && before !== undefined) {
      window.scrollBy({ top: element.getBoundingClientRect().top - before, behavior: "instant" });
    }
  };
};
