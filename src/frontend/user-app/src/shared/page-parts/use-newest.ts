import { useCallback, useLayoutEffect, useRef } from "react";

/**
 * Keeps a function the same object at each drawing, for a part of the page that is drawn again only when something it
 * gets is another one. A call runs the function of the last drawing that is on the page, so a press never acts on what
 * an older one knew. It is for presses and for what runs after them, and is not called while the page is drawn.
 *
 * @typeParam Arguments - What the function takes.
 * @typeParam Result - What it gives.
 * @param run - The function of this drawing.
 * @returns The function that stays the same.
 */
export const useNewest = <Arguments extends readonly unknown[], Result>(
  run: (...given: Arguments) => Result,
): ((...given: Arguments) => Result) => {
  const runRef = useRef(run);

  useLayoutEffect(() => {
    runRef.current = run;
  });

  return useCallback((...given) => runRef.current(...given), []);
};
