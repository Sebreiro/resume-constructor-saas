import { Fragment, Slice } from "@tiptap/pm/model";
import type { Node } from "@tiptap/pm/model";

/**
 * Makes one line of pasted contents, because a formatted text is one paragraph: the blocks of the paste, such as
 * paragraphs, list items and the cells of a table, are joined with a space. Without this step the editor keeps only the
 * first block. The marks of the text stay, and an empty block adds no space.
 *
 * @param slice - The pasted contents, already in the schema of the editor.
 * @returns The same text without blocks.
 */
export const joinBlocks = (slice: Slice): Slice => {
  const nodes: Node[] = [];
  slice.content.descendants((node) => {
    if (node.isTextblock && node.content.size > 0 && nodes.length > 0) {
      nodes.push(node.type.schema.text(" "));
    }
    if (node.isText) {
      nodes.push(node);
    }
    return true;
  });
  return new Slice(Fragment.fromArray(nodes), 0, 0);
};
