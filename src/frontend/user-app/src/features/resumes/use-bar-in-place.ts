import { useLayoutEffect, useRef } from "react";
import type { RefObject } from "react";

/**
 * The space that stays free between the bar and what has focus or what a link leads to, in pixels.
 */
const spaceUnderBar = 16;

const rootSettings = ["overflow-anchor", "scroll-padding-top", "--bar-height"] as const;

/**
 * Gives the height at the top of the window that a control with focus must not touch: the bar and the space under it.
 * The browser keeps it free by itself when it scrolls to something.
 *
 * @returns The height in pixels.
 */
export const readBarRoom = (): number => Number.parseFloat(getComputedStyle(document.documentElement).scrollPaddingTop);

/**
 * Gives how far the control with focus reaches into the room of the bar. A control above the bar on the page is never
 * under it, and one that is scrolled out of the window is not looked at by anybody.
 *
 * @returns The distance in pixels; zero when the bar does not touch it.
 */
export const readCoveredHeight = (): number => {
  const control = document.activeElement?.closest("#choices, #content") ? document.activeElement : null;
  const place = control?.getBoundingClientRect();
  return place === undefined || place.bottom <= 0 ? 0 : Math.max(0, readBarRoom() - place.top);
};

/**
 * Scrolls the page by the least that takes the control with focus out of the room of the bar.
 */
export const freeFromBar = (): void => {
  window.scrollBy({ top: -readCoveredHeight(), behavior: "instant" });
};

const giveRoom = (height: number): void => {
  const { style } = document.documentElement;
  style.setProperty("scroll-padding-top", `${String(height + spaceUnderBar)}px`);
  style.setProperty("--bar-height", `${String(height)}px`);
};

const heightOf = (bar: Element | null): number => bar?.getBoundingClientRect().height ?? 0;

/**
 * Keeps the page in place under a bar that sticks to the top of the window.
 *
 * - The browser keeps the height of the bar and a space under it free for everything it scrolls to, and the page finds
 *   the height in `--bar-height`.
 * - When a text of the bar makes it higher or lower, the page is scrolled by the difference in the same step, so what
 *   stands under the pointer stays there. Only when the control with focus would then lie under the bar does the page
 *   move, by the least that frees it.
 * - The browser's own keeping of the scroll position is off meanwhile, or the page would move twice.
 *
 * A window that changes its width moves everything anyhow, so then only the room is measured again. When the bar
 * leaves, the page has the settings it had before.
 *
 * @returns The ref of the bar.
 */
export const useBarInPlace = (): RefObject<HTMLDivElement | null> => {
  const barRef = useRef<HTMLDivElement>(null);
  const heightRef = useRef(0);

  useLayoutEffect(() => {
    const bar = barRef.current;
    const { style } = document.documentElement;
    const before = rootSettings.map((name) => [name, style.getPropertyValue(name)] as const);
    const renew = (): void => {
      heightRef.current = heightOf(bar);
      giveRoom(heightRef.current);
    };
    const watcher = new ResizeObserver(renew);

    style.setProperty("overflow-anchor", "none");
    renew();
    if (bar !== null) {
      watcher.observe(bar);
    }
    return () => {
      watcher.disconnect();
      before.forEach(([name, value]) => {
        style.setProperty(name, value);
      });
    };
  }, []);

  useLayoutEffect(() => {
    const height = heightOf(barRef.current);
    const grownBy = height - heightRef.current;
    if (grownBy !== 0) {
      heightRef.current = height;
      giveRoom(height);
      window.scrollBy({ top: grownBy, behavior: "instant" });
      freeFromBar();
    }
  });

  return barRef;
};
