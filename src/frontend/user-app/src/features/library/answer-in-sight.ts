import { useEffect, useEffectEvent, useRef } from "react";
import type { RefObject } from "react";
import type { FormMessageProps } from "@/shared/ui";
import { isFocusWith } from "./use-library-focus";

/**
 * Scrolls the page at once: see {@link bringIntoSight}.
 */
const scrollToAnswer = (answer: Element): void => {
  const height = window.innerHeight;
  const own = answer.getBoundingClientRect();
  const focused = document.activeElement?.getBoundingClientRect() ?? own;
  const both = { top: Math.min(own.top, focused.top), bottom: Math.max(own.bottom, focused.bottom) };
  const { top, bottom } = both.bottom - both.top <= height ? both : own;
  const isFromTop = top < 0 || bottom - top > height;

  window.scrollBy({ top: isFromTop ? Math.floor(top) : Math.max(0, Math.ceil(bottom - height)), behavior: "instant" });
};

/**
 * Scrolls the page as little as it takes to show an answer whole. What has keyboard focus, such as the pressed button,
 * comes into the window with it when the window has the height for both. An answer higher than the window is shown from
 * its first line. Focus does not move.
 *
 * It waits until the browser has drawn the page once with the answer. A form that came with it has its place by then,
 * and WebKit, which scrolls to an element that took focus only with that drawing, has done so and scrolls nothing back.
 * Of two calls in one step the later one decides.
 *
 * @param answer - The element of the answer.
 * @returns The function that calls it off, for an answer that leaves before.
 */
export const bringIntoSight = (answer: Element): (() => void) => {
  let frame = requestAnimationFrame(() => {
    frame = requestAnimationFrame(() => {
      scrollToAnswer(answer);
    });
  });
  const callOff = (): void => {
    cancelAnimationFrame(frame);
  };
  return callOff;
};

/**
 * Keeps the answer to a request in sight, the same way in a form, a question and under a moved item. Each new answer
 * is brought into the window once the page shows it. Nothing is scrolled when only the language of an answer changes,
 * and nothing for a user who went to another place of the page while the request ran: keyboard focus tells where the
 * user is, and it is asked when the answer is shown, before anything else moves it.
 *
 * @typeParam Part - The kind of the element.
 * @param message - The message that says the answer.
 * @param keepsPage - Whether the page stays where it is for now: the request still runs, or what is open beside the
 * answer has to keep its place.
 * @param partsOf - Gives the parts of the page that a user who waits for the answer has focus in.
 * @returns The ref of the element that holds the message and everything that belongs to the answer.
 */
export const useAnswerInSight = <Part extends Element>(
  { problem, status }: FormMessageProps,
  keepsPage: boolean,
  partsOf: () => readonly (Element | null)[],
): RefObject<Part | null> => {
  const answerRef = useRef<Part>(null);
  const answer = problem?.alertKey ?? (status === undefined ? undefined : "status");
  const shown = keepsPage ? undefined : answer;

  const isUserHere = useEffectEvent(() => isFocusWith(...partsOf()));

  useEffect(() => {
    const answerPart = answerRef.current;
    return shown === undefined || answerPart === null || !isUserHere() ? undefined : bringIntoSight(answerPart);
  }, [shown]);

  return answerRef;
};
