import { EditorContent, useEditor } from "@tiptap/react";
import styles from "./bare-editor.module.css";
import { formattedTextExtensions } from "./editor-schema";
import { joinBlocks } from "./join-blocks";
import { toDocument, toRuns } from "./run-document";
import type { TextRun } from "./text-run";

/**
 * The props of {@link BareEditor}.
 */
export interface BareEditorProps {
  /** The runs the editor starts with. They are read once: a new `key` starts the editor again with other runs. */
  readonly initialRuns: readonly TextRun[];

  /** Called after each change of the text with its runs, as they were typed. */
  readonly onChange: (runs: TextRun[]) => void;

  /** The id of the element that names the editor. */
  readonly labelId: string;

  /** The ids of the lines that describe the editor, separated by blanks; no line describes it when undefined. */
  readonly lineIds: string | undefined;
}

/**
 * The text area of a formatted text, without a label, buttons or a border: it edits one paragraph with bold text and
 * links. A paste keeps only text, bold and allowed links, as one line. No typed or pasted sign is interpreted. The
 * editor writes no style element and no style attribute into the page, so a page policy that forbids inline styles
 * does not break it.
 *
 * @param props - The start runs, the change function and the ids of the label and the lines.
 * @returns The element with the editor.
 */
export const BareEditor = ({ initialRuns, onChange, labelId, lineIds }: BareEditorProps) => {
  const editor = useEditor({
    extensions: formattedTextExtensions,
    content: toDocument(initialRuns),
    injectCSS: false,
    enableInputRules: false,
    enablePasteRules: false,
    editorProps: {
      transformPasted: joinBlocks,
      attributes: {
        role: "textbox",
        "aria-multiline": "false",
        "aria-labelledby": labelId,
        ...(lineIds === undefined ? {} : { "aria-describedby": lineIds }),
        class: styles["area"] ?? "",
      },
    },
    onUpdate: ({ editor: changed }) => {
      onChange(toRuns(changed.getJSON()));
    },
  });

  return <EditorContent editor={editor} />;
};
