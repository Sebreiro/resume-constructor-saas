import { Editor } from "@tiptap/core";
import type { Node } from "@tiptap/pm/model";

/**
 * Reads the document of an editor the shared formatted text module builds: the one module that may import the editor
 * packages, by their name and by a sub-path.
 *
 * @returns The document.
 */
export const emptyDocument = (): Node => new Editor().state.doc;

/**
 * Loads the editor on demand, which the shared formatted text module may do as well.
 *
 * @returns The package.
 */
export const loadEditor = async (): Promise<unknown> => await import("@tiptap/core");
