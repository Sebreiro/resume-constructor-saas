import type { JSONContent } from "@tiptap/core";
import { isSafeLink } from "./safe-link";
import type { TextRun } from "./text-run";

const marksOf = ({ isBold, link }: TextRun) => [
  ...(isBold ? [{ type: "bold" }] : []),
  ...(link !== undefined && isSafeLink(link) ? [{ type: "link", attrs: { href: link } }] : []),
];

const textNodesOf = (node: JSONContent): readonly JSONContent[] =>
  node.type === "text" ? [node] : (node.content ?? []).flatMap(textNodesOf);

const linkOf = ({ marks = [] }: JSONContent): string | undefined => {
  const href: unknown = marks.find((mark) => mark.type === "link")?.attrs?.["href"];
  return typeof href === "string" ? href : undefined;
};

/**
 * Turns the runs of a text into the document the editor starts with: one paragraph with one text node for each run.
 * An empty run is left out, because the editor has no empty text. A run whose address fails the check becomes text
 * without a link.
 *
 * @param runs - The runs of the text.
 * @returns The document for the editor.
 */
export const toDocument = (runs: readonly TextRun[]): JSONContent => ({
  type: "doc",
  content: [
    {
      type: "paragraph",
      content: runs
        .filter(({ text }) => text !== "")
        .map((run) => ({ type: "text", text: run.text, marks: marksOf(run) })),
    },
  ],
});

/**
 * Reads the runs of a document of the editor.
 *
 * @param document - The document, as the editor gives it.
 * @returns One run for each text node of the document, in their order, with the text as it was typed.
 */
export const toRuns = (document: JSONContent): TextRun[] =>
  textNodesOf(document).map((node) => ({
    text: node.text ?? "",
    isBold: (node.marks ?? []).some((mark) => mark.type === "bold"),
    link: linkOf(node),
  }));
