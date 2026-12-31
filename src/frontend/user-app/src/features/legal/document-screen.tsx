import type { ReactElement } from "react";

/**
 * One section of a document: its heading and the paragraph under it.
 */
export interface DocumentSection {
  /** The heading of the section. */
  readonly heading: string;

  /** The paragraph of the section. */
  readonly text: string;
}

/**
 * The props of {@link DocumentScreen}.
 */
export interface DocumentScreenProps {
  /** The title of the document. */
  readonly title: string;

  /** The note that says the text is a draft. */
  readonly draftNote: string;

  /** The version name of the document. */
  readonly version: string;

  /** The sections of the document, in reading order. */
  readonly sections: readonly DocumentSection[];
}

/**
 * The base of the document pages. It renders nothing of a document yet.
 *
 * @returns The section of the page.
 */
export const DocumentScreen: (props: DocumentScreenProps) => ReactElement = () => <section />;
