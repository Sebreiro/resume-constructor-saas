import { useLayoutEffect, useRef } from "react";
import type { ReactNode } from "react";
import { createPortal } from "react-dom";
import type { PagePartProps } from "./library-page";

/**
 * The props of {@link PlacedForm}.
 */
export interface PlacedFormProps extends PagePartProps {
  /** The form. */
  readonly children: ReactNode;
}

const nothing = (): void => undefined;

/**
 * Remembers which field of a part has keyboard focus, and where the cursor is in it.
 *
 * @param part - The part.
 * @returns The function that gives back what was lost of both; it does nothing when focus was not in the part.
 */
const rememberFocus = (part: HTMLElement): (() => void) => {
  const focused = document.activeElement;
  if (!(focused instanceof HTMLElement) || !part.contains(focused)) {
    return nothing;
  }
  const [start, end] = focused instanceof HTMLInputElement ? [focused.selectionStart, focused.selectionEnd] : [];
  const selection = document.getSelection();
  const { anchorNode = null, anchorOffset = 0, focusNode = null, focusOffset = 0 } = selection ?? {};

  return () => {
    if (document.activeElement !== focused) {
      focused.focus({ preventScroll: true });
    }
    if (focused instanceof HTMLInputElement && typeof start === "number" && typeof end === "number") {
      focused.setSelectionRange(start, end);
    } else if (focused.isContentEditable && anchorNode !== null && focusNode !== null) {
      selection?.setBaseAndExtent(anchorNode, anchorOffset, focusNode, focusOffset);
    }
  };
};

/**
 * Moves an element with everything in it to the end of another one, and keeps the focus and the cursor in it. A browser
 * that can move an element without taking it out of the page does so: then focus never leaves the field. It still drops
 * the cursor of an area with formatted text.
 *
 * @param element - The element.
 * @param place - Where it goes.
 */
const moveInto = (element: HTMLElement, place: HTMLElement): void => {
  const giveFocusBack = rememberFocus(element);
  if (element.isConnected && place.isConnected && "moveBefore" in Element.prototype) {
    place.moveBefore(element, null);
  } else {
    place.append(element);
  }
  giveFocusBack();
};

/**
 * The place where the open form stands: the one of an add button, or the one of the text of an item. The form is not
 * drawn by the part around it, so a form that gets another place is the same form still, with its fields, its focus
 * and its cursor, and no key press is lost. Between two places it waits at the end of the document, within one step.
 * After that step it leaves the document when no other place took it.
 *
 * @param props - The page.
 * @returns The place.
 */
export const FormPlace = ({ page }: PagePartProps) => {
  const placeRef = useRef<HTMLDivElement>(null);
  const { formHost } = page.openPart;

  useLayoutEffect(() => {
    if (placeRef.current === null) {
      return nothing;
    }
    moveInto(formHost, placeRef.current);
    return () => {
      moveInto(formHost, document.body);
      queueMicrotask(() => {
        if (formHost.parentElement === document.body) {
          formHost.remove();
        }
      });
    };
  }, [formHost]);

  return <div ref={placeRef} />;
};

/**
 * Draws the open form into the element that stands in the {@link FormPlace}. It comes after every place of the page, so
 * the form is on the page when its own parts look for it. The element leaves the document with the form.
 *
 * @param props - The page and the form.
 * @returns The form, wherever its place is.
 */
export const PlacedForm = ({ page, children }: PlacedFormProps) => createPortal(children, page.openPart.formHost);
