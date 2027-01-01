import { useEffect, useEffectEvent, useState } from "react";
import { useTranslation } from "@/shared/i18n";
import { FormMessage } from "@/shared/ui";
import type { FormMessageProps } from "@/shared/ui";
import styles from "./google-notice.module.css";
import { googleResultCodes, googleResultLook, readGoogleResult } from "./google-result";
import type { GoogleResultCode } from "./google-result";

/**
 * The props of {@link GoogleNotice}.
 */
export interface GoogleNoticeProps {
  /** The `google` value of the address of the page, as it is; nothing when the address holds none. */
  readonly value: string | undefined;

  /** Called when the notice has read a value, so the page takes the value out of its address. */
  readonly onRead: () => void;
}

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
 * @returns The props of the form message; empty without a code.
 */
export const useNoticeMessage = (code: GoogleResultCode | undefined): FormMessageProps => {
  const { t } = useTranslation("account");
  if (code === undefined) {
    return {};
  }
  const { key, kind } = googleResultLook(code);

  return kind === "problem"
    ? { problem: { text: t(key), alertKey: googleResultCodes.indexOf(code) } }
    : { status: { tone: statusTones[kind], text: t(key) } };
};

/**
 * The page notice of the sign-in page: it tells the visitor how a trip to Google ended, with one of four fixed
 * texts. A cancel is written into the status element with the muted dot, because it is the visitor's own choice.
 * A failed sign-in, an address Google does not call verified and an account that exists and is not connected are
 * each an alert with the red dot.
 *
 * The first render holds the shared form message at rest: its one status element, empty, and no alert. The text
 * is written later, by an effect that waits until the browser has painted that first render, so the status element
 * is on the page before its text and an alert is a new element, which is what a screen reader announces. A part
 * that is mounted twice, as the development build mounts it, gives up the first wait and writes once. The notice
 * keeps what it wrote until it leaves the page, also after the value is gone from its props, and nothing on the
 * page removes it.
 *
 * The value of the address is only compared with the fixed codes of the page and never rendered: every text comes
 * from the `account` translation files by the key of the code, and follows a change of the language. A value that
 * is no code of the sign-in page writes nothing. Every value that was read, a code or not, is reported through
 * `onRead` once, so the page removes it from its address. Without a value nothing is read and nothing is reported.
 *
 * At rest the block has no height. With a text it sits 16 px under what is above it, as every form message does,
 * and it is at most 560 px wide; a longer text wraps inside it.
 *
 * @param props - The value of the address and the callback.
 * @returns The block with the form message.
 */
export const GoogleNotice = ({ value, onRead }: GoogleNoticeProps) => {
  const [written, setWritten] = useState<GoogleResultCode>();
  const message = useNoticeMessage(written);

  const read = useEffectEvent((raw: string) => {
    const code = readGoogleResult(raw, "signIn");
    if (code !== undefined) {
      setWritten(code);
    }
    onRead();
  });

  useEffect(
    () =>
      value === undefined
        ? undefined
        : afterNextPaint(() => {
            read(value);
          }),
    [value],
  );

  return (
    <div className={styles["notice"]}>
      <FormMessage {...message} />
    </div>
  );
};
