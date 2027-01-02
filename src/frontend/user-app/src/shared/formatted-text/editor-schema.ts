import { Mark, mergeAttributes } from "@tiptap/core";
import type { Extensions } from "@tiptap/core";
import { Bold } from "@tiptap/extension-bold";
import { Document } from "@tiptap/extension-document";
import { Paragraph } from "@tiptap/extension-paragraph";
import { Text } from "@tiptap/extension-text";
import { UndoRedo } from "@tiptap/extensions/undo-redo";
import { isSafeLink } from "./safe-link";

/**
 * The link of the editor. A pasted link becomes one only when its address passes {@link isSafeLink}; the text of any
 * other link stays as text. Text typed at the end of a link is not part of it.
 */
const LinkMark = Mark.create({
  name: "link",
  inclusive: false,
  addAttributes: () => ({ href: { default: null } }),
  parseHTML: () => [
    {
      tag: "a[href]",
      getAttrs: (element) => {
        const href = element.getAttribute("href") ?? "";
        return isSafeLink(href) ? { href } : false;
      },
    },
  ],
  renderHTML: ({ HTMLAttributes }) => ["a", mergeAttributes(HTMLAttributes, { rel: "noopener noreferrer" }), 0],
});

/**
 * The paragraph of the editor. A pasted cell of a table and a term of a list of terms become paragraphs too: the parser
 * of the package takes them for a part of the line they stand in, and would write the words of two cells together.
 * `joinBlocks` then puts a blank between them, as between any two blocks. The other blocks of a page the parser knows.
 */
const TextBlock = Paragraph.extend({ parseHTML: () => ["p", "td", "th", "dt"].map((tag) => ({ tag })) });

/**
 * Everything the editor of a formatted text knows: one paragraph of text, bold, a link, and its own undo. The schema
 * is closed, so whatever it does not name, such as an image, a script or a heading, cannot be in the document.
 */
export const formattedTextExtensions: Extensions = [
  Document.extend({ content: "paragraph" }),
  TextBlock,
  Text,
  Bold,
  LinkMark,
  UndoRedo,
];
