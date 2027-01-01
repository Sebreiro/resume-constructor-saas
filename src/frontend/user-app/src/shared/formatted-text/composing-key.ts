import { useCallback, useEffect, useRef } from "react";

/**
 * How long after the end of a composition a key press can be the one that ended it, as the editor package counts too.
 */
const sameKeyMs = 500;

const never = Number.NEGATIVE_INFINITY;

/**
 * Tells of a key press whether it belongs to a composition: to a word an input method still puts together, as for
 * Japanese, Chinese or Korean. Such a press, mostly Enter or Escape, answers the input method and means nothing to the
 * form.
 *
 * Most browsers say so on the press itself. Safari ends the composition first and sends the key that ended it after
 * that, as a press like any other. So a press also counts as part of the composition when it comes shortly after the
 * end and no key was let go between the two. Once the key is let go, the next press is one of the user.
 *
 * @returns The function that tells it of a press, the same one at every render.
 */
export const useIsComposingKey = (): ((press: KeyboardEvent) => boolean) => {
  const endedAtRef = useRef(never);

  useEffect(() => {
    const end = ({ timeStamp }: Event): void => {
      endedAtRef.current = timeStamp;
    };
    const letGo = (): void => {
      endedAtRef.current = never;
    };
    document.addEventListener("compositionend", end, true);
    document.addEventListener("keyup", letGo, true);
    return () => {
      document.removeEventListener("compositionend", end, true);
      document.removeEventListener("keyup", letGo, true);
    };
  }, []);

  return useCallback(({ isComposing, timeStamp }) => isComposing || timeStamp - endedAtRef.current < sameKeyMs, []);
};
