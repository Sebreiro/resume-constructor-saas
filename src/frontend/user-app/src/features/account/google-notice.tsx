import { useEffect, useEffectEvent, useState } from "react";
import { FormMessage } from "@/shared/ui";
import styles from "./google-notice.module.css";
import { readGoogleResult } from "./google-result";
import type { GoogleResultCode } from "./google-result";
import { afterNextPaint, useNoticeMessage } from "./use-notice-message";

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
  const message = useNoticeMessage(written, "signIn");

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
