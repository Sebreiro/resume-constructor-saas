import { useTranslation } from "@/shared/i18n";
import type { FormMessageProps } from "@/shared/ui";
import { googleResultCodes, googleResultLook } from "./google-result";
import type { GoogleResultCode, GoogleResultPage } from "./google-result";

/**
 * The tone of the status element for each look that is no problem: the muted dot for a notice, the green dot for a
 * success.
 */
const statusTones = { notice: "progress", success: "success" } as const;

/**
 * Runs a function once the browser has painted what is on the page now: the first animation frame comes before
 * that paint, and the second one after it, so the function runs after a paint that did not hold what it writes.
 *
 * @param run - The function to run.
 * @returns A function that gives the run up, for the time before it ran.
 */
export const afterNextPaint = (run: () => void): (() => void) => {
  let frame = requestAnimationFrame(() => {
    frame = requestAnimationFrame(run);
  });

  return () => {
    cancelAnimationFrame(frame);
  };
};

/**
 * Builds the two props of the form message for the code a part has written, in the active language: the page
 * notice of the sign-in page, and the Google row of the account page. A problem is the alert, with the place of
 * its code in the list as the alert key, so another problem is a new alert. It never has a trace id line: the
 * result came with a redirect, and no trace id reached the app.
 *
 * @param code - The written code; nothing before a code was written.
 * @param page - The page that shows the result, which picks the text of a failed trip.
 * @returns The props of the form message; empty without a code.
 */
export const useNoticeMessage = (code: GoogleResultCode | undefined, page: GoogleResultPage): FormMessageProps => {
  const { t } = useTranslation("account");
  if (code === undefined) {
    return {};
  }
  const { key, kind } = googleResultLook(code, page);

  return kind === "problem"
    ? { problem: { text: t(key), alertKey: googleResultCodes.indexOf(code) } }
    : { status: { tone: statusTones[kind], text: t(key) } };
};
