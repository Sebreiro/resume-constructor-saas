import { Editor } from "@tiptap/core";
import type { Node } from "@tiptap/pm/model";

export type { EditorView } from "prosemirror-view";

/**
 * Reads the document of an editor the feature builds itself, so it bypasses the shared formatted text module: one
 * import names an editor package, one names a sub-path, and one passes on a type of the package under it.
 *
 * @returns The document.
 */
export const emptyDocument = (): Node => new Editor().state.doc;

/**
 * Loads the editor on demand, which bypasses the shared formatted text module as well.
 *
 * @returns The package.
 */
export const loadEditor = async (): Promise<unknown> => await import("@tiptap/core");

/**
 * Loads the package under the editor on demand, by a sub-path.
 *
 * @returns The package.
 */
export const loadView = async (): Promise<unknown> => await import("prosemirror-view/dist/index.js");
