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
 * A run with the place in the text where it starts, which is its key.
 */
interface PlacedRun extends TextRun {
  /** The number of characters before the run. */
  readonly start: number;
}

/**
 * Gives each run its place. An empty run shows nothing and is left out, so no two runs start at one place. A link whose
 * address fails {@link isSafeLink} is left out of its run.
 */
const placeRuns = (runs: readonly TextRun[]): readonly PlacedRun[] => {
  let end = 0;
  return runs
    .filter(({ text }) => text !== "")
    .map(({ text, isBold, link }) => {
      const start = end;
      end += text.length;
      return { text, isBold, link: link !== undefined && isSafeLink(link) ? link : undefined, start };
    });
};

/**
 * Puts the neighbours with one address together, and the neighbours without one. A stored text has a run for each
 * change of its look, so a link with a bold word in it is several runs, and for a reader it is one link.
 */
const groupByLink = (runs: readonly PlacedRun[]): readonly (readonly [PlacedRun, ...PlacedRun[]])[] => {
  const groups: [PlacedRun, ...PlacedRun[]][] = [];
  for (const run of runs) {
    const last = groups.at(-1);
    if (last !== undefined && last[0].link === run.link) {
      last.push(run);
    } else {
      groups.push([run]);
    }
  }
  return groups;
};

const Words = ({ runs }: { readonly runs: readonly PlacedRun[] }) =>
  runs.map(({ text, isBold, start }) => (isBold ? <strong key={start}>{text}</strong> : text));

/**
 * Shows a formatted text as one paragraph: its words, bold words and links. Neighbouring runs with one address are one
 * link, with its bold words inside it. A link opens a new tab, which gets no handle on this page. The address of a run
 * is checked again here, whatever checked it before it was stored: a run whose address fails {@link isSafeLink} is
 * shown as text. Nothing in a text is read as markup, the text has the writing direction of its own words, and a long
 * word breaks. The part needs no code of the editor.
 *
 * @param props - The runs of the text.
 * @returns The paragraph.
 */
export const FormattedText = ({ runs }: FormattedTextProps) => (
  <p className={styles["text"]} dir="auto">
    {groupByLink(placeRuns(runs)).map((group) => {
      const [{ link, start }] = group;
      return link === undefined ? (
        <Words key={start} runs={group} />
      ) : (
        <TextLink key={start} href={link} newTab>
          <Words runs={group} />
        </TextLink>
      );
    })}
  </p>
);
