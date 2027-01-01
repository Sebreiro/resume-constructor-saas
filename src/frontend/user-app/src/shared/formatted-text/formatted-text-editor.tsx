/**
 * What a form can ask of the field of a formatted text.
 */
export interface FormattedTextHandle {
  /** Moves keyboard focus to the area. */
  readonly focus: () => void;

  /** Settles an open link part before a save. */
  readonly settleLink: () => boolean;
}
