import { getMarkRange, getMarkType } from "@tiptap/core";
import type { Editor } from "@tiptap/react";
import { useEffect, useImperativeHandle, useRef, useState } from "react";
import type { KeyboardEvent, Ref, RefObject } from "react";
import { requiredError, useErrorLines } from "@/shared/forms";
import type { FieldError } from "@/shared/forms";
import { useTranslation } from "@/shared/i18n";
import { Button, TextField } from "@/shared/ui";
import { useIsComposingKey } from "./composing-key";
import styles from "./formatted-text-field.module.css";
import { isSafeLink, withScheme } from "./safe-link";

/**
 * A stretch of the text in the editor, by the positions of the editor.
 */
interface TextRange {
  /** The position before the first character. */
  readonly from: number;

  /** The position after the last character. */
  readonly to: number;
}

/**
 * The words a link is set on or removed from.
 */
export interface LinkTarget extends TextRange {
  /** The address of the link the words are; the words are no link when undefined. */
  readonly address: string | undefined;
}

const linkOf = ({ state }: Editor): LinkTarget | undefined => {
  const { doc, schema, selection } = state;
  const type = getMarkType("link", schema);
  const range = getMarkRange(selection.$from, type);
  if (range === undefined || selection.to > range.to) {
    return undefined;
  }
  const address: unknown = type.isInSet(doc.nodeAt(range.from)?.marks ?? [])?.attrs["href"];
  return { from: range.from, to: range.to, address: typeof address === "string" ? address : undefined };
};

const selectedWordsOf = ({ state }: Editor): LinkTarget | undefined => {
  const { from, to } = state.selection;
  const text = state.doc.textBetween(from, to);
  const first = from + text.length - text.trimStart().length;
  const last = to - text.length + text.trimEnd().length;
  return first < last ? { from: first, to: last, address: undefined } : undefined;
};

/**
 * Finds the words "Link" works on. Inside one link that is the whole link, so a link is never cut in two by accident.
 * Else it is the selection without the blanks around it.
 *
 * @param editor - The editor.
 * @returns The words, or nothing when the cursor is in no link and no word is selected.
 */
export const linkTargetOf = (editor: Editor): LinkTarget | undefined => linkOf(editor) ?? selectedWordsOf(editor);

/**
 * Keeps a stretch of the text in step with what is typed around it. It is empty once its words were deleted.
 */
const useFollowedRange = (editor: Editor, start: TextRange): RefObject<TextRange> => {
  const rangeRef = useRef(start);
  useEffect(() => {
    const follow = ({ transaction: { mapping } }: { readonly transaction: Editor["state"]["tr"] }): void => {
      const { from, to } = rangeRef.current;
      rangeRef.current = { from: mapping.map(from, 1), to: mapping.map(to, -1) };
    };
    editor.on("transaction", follow);
    return () => {
      editor.off("transaction", follow);
    };
  }, [editor]);
  return rangeRef;
};

const changeLink = (editor: Editor, { from, to }: TextRange, address: string | undefined): void => {
  const { schema, tr } = editor.state;
  const type = getMarkType("link", schema);
  if (from < to) {
    editor.view.dispatch(
      address === undefined ? tr.removeMark(from, to, type) : tr.addMark(from, to, type.create({ href: address })),
    );
  }
};

const maxAddressLength = 1000;

const checkAddress = (address: string): FieldError | undefined => {
  if (address === "") {
    return requiredError;
  }
  if (address.length > maxAddressLength) {
    return { code: "TooLong", limit: maxAddressLength };
  }
  return isSafeLink(address) ? undefined : { code: "Invalid" };
};

const linkFields = ["address"] as const;

/**
 * What the field asks of its open link part.
 */
export interface LinkPartHandle {
  /** Sets a typed address before a save and closes the part; tells whether the save may go on. */
  readonly settle: () => boolean;
}

/**
 * The props of {@link LinkPart}.
 */
export interface LinkPartProps {
  /** The editor. */
  readonly editor: Editor;

  /** The words the part was opened for. */
  readonly target: LinkTarget;

  /** Closes the part and moves no focus. */
  readonly onClose: () => void;

  /** Closes the part and moves focus to the text. */
  readonly onBack: () => void;

  /** Called when the address is typed, with whether it is one that would be lost when the part is closed. */
  readonly onTyped: (isTyped: boolean) => void;

  /** Receives the function that settles the part. */
  readonly ref: Ref<LinkPartHandle>;
}

/**
 * Keeps the address of the link part, its check and its error line. An address without a scheme gets `https://`
 * before the check. An address that fails the check stays in the field, with the line under it.
 */
const useLinkAddress = ({ editor, target }: LinkPartProps) => {
  const { t, language } = useTranslation("library");
  const inputRef = useRef<HTMLInputElement>(null);
  const rangeRef = useFollowedRange(editor, target);
  const [address, setAddress] = useState(target.address ?? "");
  const lines = useErrorLines(linkFields, { address: inputRef }, (_field, { code, limit = 0 }) => {
    if (code === "TooLong") {
      return t("fieldError.tooLong", { max: new Intl.NumberFormat(language).format(limit) });
    }
    return t(code === "Required" ? "fieldError.linkRequired" : "fieldError.bulletLinkInvalid");
  });

  useEffect(() => {
    inputRef.current?.focus();
  }, []);

  const set = (): boolean => {
    const link = withScheme(address.trim());
    const isRefused = lines.show({ address: checkAddress(link) });
    if (!isRefused) {
      changeLink(editor, rangeRef.current, link);
    }
    return !isRefused;
  };

  const remove = (): void => {
    changeLink(editor, rangeRef.current, undefined);
  };

  return { inputRef, address, setAddress, line: lines.lineOf("address"), set, remove };
};

/**
 * The props of {@link LinkActions}.
 */
interface LinkActionsProps {
  /** Sets the typed address. */
  readonly onSet: () => void;

  /** Removes the link; the words are no link when undefined. */
  readonly onRemove: (() => void) | undefined;

  /** Closes the part and changes nothing. */
  readonly onBack: () => void;
}

const LinkActions = ({ onSet, onRemove, onBack }: LinkActionsProps) => {
  const { t } = useTranslation("library");
  return (
    <div className={styles["actions"]}>
      <Button variant="tonal" onClick={onSet}>
        {t("link.set")}
      </Button>
      {onRemove === undefined ? null : (
        <Button variant="tonal" onClick={onRemove}>
          {t("link.remove")}
        </Button>
      )}
      <Button variant="tonal" onClick={onBack}>
        {t("link.back")}
      </Button>
    </div>
  );
};

/**
 * The part of the field in which the address of a link is typed: the address field and its buttons. It takes focus
 * when it is put on the page. "Set the link" and Enter put the link on the words the part was opened for, also when
 * other words were selected or typed meanwhile, and never save the form. "Remove the link" is there only for a link.
 *
 * @param props - The editor, the words, the functions that close the part and the handle.
 * @returns The part.
 */
export const LinkPart = (props: LinkPartProps) => {
  const { target, onClose, onBack, onTyped, ref } = props;
  const { t } = useTranslation("library");
  const isComposingKey = useIsComposingKey();
  const { inputRef, address, setAddress, line, set, remove } = useLinkAddress(props);

  useImperativeHandle(ref, () => ({
    settle: () => {
      const isSettled = address.trim() === "" || set();
      if (isSettled) {
        onClose();
      }
      return isSettled;
    },
  }));

  const setAndReturn = (): void => {
    if (set()) {
      onBack();
    }
  };
  const removeAndReturn = (): void => {
    remove();
    onBack();
  };
  const setByEnter = (event: KeyboardEvent): void => {
    if (event.key === "Enter" && !isComposingKey(event.nativeEvent)) {
      event.preventDefault();
      setAndReturn();
    }
  };

  return (
    <div className={styles["link"]}>
      <TextField
        {...line}
        ref={inputRef}
        label={t("field.link")}
        hint={t("link.hint")}
        value={address}
        inputMode="url"
        autoComplete="off"
        autoCapitalize="none"
        spellCheck={false}
        onKeyDown={setByEnter}
        onChange={({ target: { value } }) => {
          setAddress(value);
          onTyped(value.trim() !== "" && value !== target.address);
        }}
      />
      <LinkActions
        onSet={setAndReturn}
        onRemove={target.address === undefined ? undefined : removeAndReturn}
        onBack={onBack}
      />
    </div>
  );
};
