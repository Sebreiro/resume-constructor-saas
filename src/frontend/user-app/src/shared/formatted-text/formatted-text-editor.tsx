import { useEditorState } from "@tiptap/react";
import type { Editor } from "@tiptap/react";
import { useImperativeHandle, useRef, useState } from "react";
import type { KeyboardEvent, MouseEvent, ReactNode, Ref, RefObject } from "react";
import { useTranslation } from "@/shared/i18n";
import { Button } from "@/shared/ui";
import { BareEditor } from "./bare-editor";
import type { BareEditorProps } from "./bare-editor";
import { isComposingKey } from "./composing-key";
import styles from "./formatted-text-field.module.css";
import { LinkPart, linkTargetOf } from "./link-part";
import type { LinkPartHandle, LinkTarget } from "./link-part";

/**
 * What a form can ask of the field of a formatted text.
 */
export interface FormattedTextHandle {
  /**
   * Moves keyboard focus to the area, with the selection it had. An area that is not whole in the window comes to its
   * middle, as a browser does with a field. Of an area higher than the window the part with the cursor is shown.
   */
  readonly focus: () => void;

  /**
   * Settles an open link part, which a form does before it checks its fields for a save. A typed address is set on
   * its words, and an empty field is ignored; both close the part. An address that fails its check keeps the part
   * open, shows the error line and takes focus. Tells whether the save may go on.
   */
  readonly settleLink: () => boolean;
}

/**
 * The props a form gives the field of a formatted text for the editor inside it.
 */
export interface FormattedTextEditing extends Pick<BareEditorProps, "initialRuns" | "onChange"> {
  /** Called for Enter in the area, which a form answers with a save, as for Enter in any of its fields. */
  readonly onEnter: () => void;

  /** Called with whether the link part holds a typed address that is not set yet: then the form counts as changed. */
  readonly onLinkTyped: (isTyped: boolean) => void;

  /** Receives the element of the area, for the error lines of the form, which move focus to it. */
  readonly areaRef: RefObject<HTMLElement | null>;

  /** Receives what the form can ask of the field. */
  readonly ref: Ref<FormattedTextHandle>;
}

/**
 * The props of {@link FormattedTextEditor}.
 */
export interface FormattedTextEditorProps extends FormattedTextEditing, Pick<BareEditorProps, "isRequired"> {
  /** The id of the label. */
  readonly labelId: string;

  /** The ids of the lines that describe the area, separated by blanks. */
  readonly lineIds: string;

  /** The id of the hint line, which also describes "Link" while it is unavailable. */
  readonly hintId: string;

  /** Whether the text has an error. */
  readonly isInvalid: boolean;
}

/**
 * Keeps focus and the selection in the area while a button is pressed, so a touch keyboard stays open.
 */
const keepFocus = (event: MouseEvent): void => {
  event.preventDefault();
};

/**
 * The props of {@link Toolbar}.
 */
interface ToolbarProps {
  /** The editor. */
  readonly editor: Editor;

  /** The id of the line that says what to do before "Link" can be used. */
  readonly hintId: string;

  /** Called for a press on "Link", also while it is unavailable. */
  readonly onLink: () => void;
}

/**
 * The two buttons above the area. They read the state of the editor themselves, so the field does not render again
 * on every key.
 */
const Toolbar = ({ editor, hintId, onLink }: ToolbarProps) => {
  const { t } = useTranslation("library");
  const { isBold, canLink } = useEditorState({
    editor,
    selector: ({ editor: current }) => ({
      isBold: current.isActive("bold"),
      canLink: linkTargetOf(current) !== undefined,
    }),
  });

  return (
    <div role="group" aria-label={t("format.group")} className={styles["toolbar"]}>
      <Button
        variant="outlined"
        size="compact"
        className={styles["toggle"]}
        aria-pressed={isBold}
        onMouseDown={keepFocus}
        onClick={() => {
          editor.commands.toggleBold();
          editor.view.focus();
        }}
      >
        {t("format.bold")}
      </Button>
      <Button
        variant="outlined"
        size="compact"
        aria-disabled={canLink ? undefined : true}
        aria-describedby={canLink ? undefined : hintId}
        onClick={onLink}
      >
        {t("format.link")}
      </Button>
    </div>
  );
};

/**
 * One opening of the link part.
 */
interface LinkOpening {
  /** The words it was opened for. */
  readonly target: LinkTarget;

  /** The number of the opening, so a press on "Link" in an open part starts the part again. */
  readonly count: number;
}

/**
 * The props of {@link EditorParts}.
 */
interface EditorPartsProps {
  /** The editor. */
  readonly editor: Editor;

  /** The area of the editor. */
  readonly area: ReactNode;

  /** The props of the whole part. */
  readonly field: FormattedTextEditorProps;
}

/**
 * The element of the area. There is none for an editor the package destroyed: it does so when the part comes onto the
 * page long after its first render, as after a wait for the code, and then makes a new editor in the same step.
 */
type AreaElement = HTMLElement | null;

const EditorParts = ({ editor, area, field: { hintId, onLinkTyped, areaRef, ref } }: EditorPartsProps) => {
  const linkPartRef = useRef<LinkPartHandle>(null);
  const [opening, setOpening] = useState<LinkOpening>();

  const closeLink = (): void => {
    setOpening(undefined);
    onLinkTyped(false);
  };
  const backToText = (): void => {
    closeLink();
    editor.view.focus();
  };
  const openLink = (): void => {
    const target = linkTargetOf(editor);
    if (target !== undefined) {
      setOpening((last) => ({ target, count: (last?.count ?? 0) + 1 }));
      onLinkTyped(false);
    }
  };
  const closeByEscape = (event: KeyboardEvent): void => {
    if (event.key === "Escape" && opening !== undefined && !isComposingKey(event.nativeEvent)) {
      event.stopPropagation();
      backToText();
    }
  };

  useImperativeHandle<AreaElement, AreaElement>(areaRef, () => (editor.isDestroyed ? null : editor.view.dom), [editor]);
  useImperativeHandle(ref, () => ({
    focus: () => {
      if (editor.isDestroyed) {
        return;
      }
      const { top, bottom } = editor.view.dom.getBoundingClientRect();
      editor.view.focus();
      if (top < 0 || bottom > window.innerHeight) {
        editor.view.dom.scrollIntoView({ block: "center" });
      }
      editor.commands.scrollIntoView();
    },
    settleLink: () => linkPartRef.current?.settle() ?? true,
  }));

  return (
    <div onKeyDown={closeByEscape}>
      <Toolbar editor={editor} hintId={hintId} onLink={openLink} />
      <div className={styles["area"]}>{area}</div>
      {opening === undefined ? null : (
        <LinkPart
          key={opening.count}
          editor={editor}
          target={opening.target}
          onClose={closeLink}
          onBack={backToText}
          onTyped={onLinkTyped}
          ref={linkPartRef}
        />
      )}
    </div>
  );
};

/**
 * The part of the field that needs the code of the editor: the buttons "Bold" and "Link", the area and the link part.
 * The Escape key closes an open link part and reaches nothing else on the page. Only `formatted-text-field.tsx` loads
 * this file, with an `import()` call, so the start of the app does not load the editor.
 *
 * @param props - The props of the form, and the ids and the state of the field around it.
 * @returns The buttons, the area and the open link part.
 */
export const FormattedTextEditor = (props: FormattedTextEditorProps) => (
  <BareEditor
    initialRuns={props.initialRuns}
    onChange={props.onChange}
    onEnter={props.onEnter}
    labelId={props.labelId}
    lineIds={props.lineIds}
    isRequired={props.isRequired}
    isInvalid={props.isInvalid}
  >
    {(editor, area) => <EditorParts editor={editor} area={area} field={props} />}
  </BareEditor>
);
