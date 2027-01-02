import { Editor } from "@tiptap/core";

/**
 * Builds an editor in the shared i18n module, which may import the translation library and not the editor.
 *
 * @returns The editor.
 */
export const createEditor = (): Editor => new Editor();

/**
 * Loads the editor on demand.
 *
 * @returns The package.
 */
export const loadEditor = async (): Promise<unknown> => await import("@tiptap/core");
