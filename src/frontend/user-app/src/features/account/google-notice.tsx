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
 * The page notice of the sign-in page. Not built yet: it shows nothing.
 *
 * @param _props - The value and the callback.
 * @returns Nothing.
 */
export const GoogleNotice = (_props: GoogleNoticeProps) => null;
