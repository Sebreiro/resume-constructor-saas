import type { ComponentProps } from "react";

/**
 * The text that only a screen reader reads, not built yet: a plain paragraph.
 *
 * @param props - The text and the native attributes of a paragraph.
 * @returns The paragraph.
 */
export const ScreenReaderText = ({ children }: ComponentProps<"p">) => <p>{children}</p>;
