/**
 * A piece of a formatted text whose signs all look the same. A formatted text is a list of runs: no sign of a run is
 * markup, so nothing in it is parsed or escaped.
 */
export interface TextRun {
  /** The text of the run, as a person reads it. */
  readonly text: string;

  /** Whether the run is bold. */
  readonly isBold: boolean;

  /** The address the run links to; the run is no link when undefined. */
  readonly link: string | undefined;
}
