import type { Locator, Page } from "@playwright/test";

/**
 * Where a field stands: the edges of its label and of the field itself as distances from the top of the window, and the
 * height of the window and how far the page is scrolled.
 */
interface FieldPlace {
  /** The upper edge of the label or of the field, the higher one. */
  readonly top: number;

  /** The lower edge of the label or of the field, the lower one. */
  readonly bottom: number;

  /** The height of the window. */
  readonly height: number;

  /** How far the page is scrolled. */
  readonly scrolled: number;
}

/**
 * Measures a field together with the label that names it. It fails for a field without a label and for one of the two
 * that takes no room, so a test that reads it never passes with nothing to measure.
 *
 * @param field - An input, a select or the area of a formatted text.
 * @returns Its place in the window.
 */
export const placeOf = (field: Locator): Promise<FieldPlace> =>
  field.evaluate((element) => {
    const { labels } = element as HTMLInputElement | HTMLSelectElement;
    const label = labels?.[0] ?? document.getElementById(element.getAttribute("aria-labelledby") ?? "");
    const boxes = [label, element].map((part) => part?.getBoundingClientRect());
    if (boxes.some((box) => box === undefined || box.height === 0)) {
      throw new Error("The field has no label to measure, or one of the two takes no room.");
    }
    return {
      top: Math.min(...boxes.map((box) => box?.top ?? NaN)),
      bottom: Math.max(...boxes.map((box) => box?.bottom ?? NaN)),
      height: window.innerHeight,
      scrolled: window.scrollY,
    };
  });

/**
 * Tells whether a field and its label stand whole in the window. Less than a pixel is no cut, because a browser scrolls
 * by whole pixels.
 *
 * @param field - An input, a select or the area of a formatted text.
 * @returns Whether a person sees both.
 */
export const isWholeInWindow = async (field: Locator): Promise<boolean> => {
  const { top, bottom, height } = await placeOf(field);
  return top > -1 && bottom < height + 1;
};

/**
 * Waits until the page was drawn twice, so a move of focus or of the page that comes one drawing late is seen.
 *
 * @param page - The page of the test.
 */
export const waitForTwoDrawings = (page: Page): Promise<void> =>
  page.evaluate(
    () =>
      new Promise<void>((resolve) => {
        requestAnimationFrame(() => requestAnimationFrame(() => setTimeout(resolve)));
      }),
  );
