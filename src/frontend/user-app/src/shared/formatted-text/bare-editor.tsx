import { EditorContent, useEditor } from "@tiptap/react";
import type { Editor } from "@tiptap/react";
import type { ReactNode } from "react";
import styles from "./bare-editor.module.css";
import { isComposingKey } from "./composing-key";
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

  /** Whether the text has to be there. */
  readonly isRequired: boolean;

  /** Whether the text has an error; it has none when absent. */
  readonly isInvalid?: boolean | undefined;

  /** Called for Enter in the editor, which adds no line; nothing happens when absent. */
  readonly onEnter?: (() => void) | undefined;

  /** Puts parts that work on the editor around its area; the area stands alone when absent. */
  readonly children?: ((editor: Editor, area: ReactNode) => ReactNode) | undefined;
}

/**
 * Keeps a press on a link in the area from opening the page of the link: it only places the cursor.
 */
const openNothing = (_view: unknown, event: Event): void => {
  event.preventDefault();
};

/**
 * The text area of a formatted text, without a label, buttons or a border: it edits one paragraph with bold text and
 * links. A paste keeps only text, bold and allowed links, as one line. No typed or pasted sign is interpreted. Enter
 * is given to the form, and the Enter that ends a composed character is not. The cursor is at the end of the text from
 * the first moment on, where a form that gives the area focus lets the user go on. The editor writes no style element
 * and no style attribute into the page, so a page policy that forbids inline styles does not break it. The types of the
 * package leave out that it can give no editor for a moment, when it destroyed one that waited for its page.
 *
 * @param props - The start runs, the change function, the ids of the label and the lines, and what is around the area.
 * @returns The element with the editor.
 */
export const BareEditor = (props: BareEditorProps) => {
  const { initialRuns, onChange, labelId, lineIds, isRequired, isInvalid = false, onEnter, children } = props;
  const editor = useEditor({
    extensions: formattedTextExtensions,
    content: toDocument(initialRuns),
    injectCSS: false,
    enableInputRules: false,
    enablePasteRules: false,
    editorProps: {
      transformPasted: joinBlocks,
      handleDOMEvents: { click: openNothing },
      handleKeyDown: (_view, event) => {
        const isEnter = event.key === "Enter" && !isComposingKey(event);
        if (isEnter) {
          onEnter?.();
        }
        return isEnter;
      },
      attributes: {
        role: "textbox",
        dir: "auto",
        "aria-multiline": "false",
        ...(isRequired ? { "aria-required": "true" } : {}),
        "aria-labelledby": labelId,
        ...(lineIds === undefined ? {} : { "aria-describedby": lineIds }),
        ...(isInvalid ? { "aria-invalid": "true" } : {}),
        class: styles["area"] ?? "",
      },
    },
    onMount: ({ editor: created }) => {
      created.commands.setTextSelection(created.state.doc.content.size);
    },
    onUpdate: ({ editor: changed }) => {
      onChange(toRuns(changed.getJSON()));
    },
  }) as Editor | null;
  const area = <EditorContent editor={editor} />;

  return children === undefined || editor === null ? area : children(editor, area);
};
