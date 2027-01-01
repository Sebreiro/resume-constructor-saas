import { TextLink } from "@/shared/ui";
import styles from "./formatted-text.module.css";
import { isSafeLink } from "./safe-link";
import type { TextRun } from "./text-run";

/**
 * The props of {@link FormattedText}.
 */
export interface FormattedTextProps {
  /** The runs of the text, in their order. */
  readonly runs: readonly TextRun[];
}

/**
 * Gives each run the place in the text where it starts, which is its key. An empty run shows nothing and is left out,
 * so no two runs start at one place.
 */
const withStarts = (runs: readonly TextRun[]) => {
  let end = 0;
  return runs
    .filter(({ text }) => text !== "")
    .map((run) => {
      const start = end;
      end += run.text.length;
      return { run, start };
    });
};

const Run = ({ text, isBold, link }: TextRun) => {
  const words = isBold ? <strong>{text}</strong> : text;
  return link !== undefined && isSafeLink(link) ? (
    <TextLink href={link} newTab>
      {words}
    </TextLink>
  ) : (
    words
  );
};

/**
 * Shows a formatted text as one paragraph: its words, bold words and links. A link opens a new tab, which gets no
 * handle on this page. The address of a run is checked again here, whatever checked it before it was stored: a run
 * whose address fails {@link isSafeLink} is shown as text. Nothing in a text is read as markup, the text has the
 * writing direction of its own words, and a long word breaks. The part needs no code of the editor.
 *
 * @param props - The runs of the text.
 * @returns The paragraph.
 */
export const FormattedText = ({ runs }: FormattedTextProps) => (
  <p className={styles["text"]} dir="auto">
    {withStarts(runs).map(({ run, start }) => (
      <Run key={start} {...run} />
    ))}
  </p>
);
