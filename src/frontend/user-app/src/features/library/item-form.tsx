import { useId, useLayoutEffect, useRef } from "react";
import type { ReactNode, SubmitEvent } from "react";
import { useTranslation } from "@/shared/i18n";
import { Button, FormMessage, PrimaryButton } from "@/shared/ui";
import type { ButtonProps, FormMessageProps } from "@/shared/ui";
import { useAnswerInSight } from "./answer-in-sight";
import { ConflictBlock } from "./conflict-block";
import styles from "./item-form.module.css";
import type { LibraryPage } from "./library-page";
import type { ItemFormState } from "./use-item-save";
import type { LibraryPlace } from "./use-library-focus";
import { useIsWaiting } from "./waiting-part";

/**
 * The props of {@link ItemForm}.
 */
export interface ItemFormProps {
  /** The title line, which names the form. */
  readonly title: string;

  /** What `useItemSave` gives the frame of a form. */
  readonly form: ItemFormState;

  /** The fields. */
  readonly children: ReactNode;

  /** Whether the form is as wide as a text that is read, for a field with a paragraph; left out for single lines. */
  readonly isWide?: boolean;
}

/**
 * The props of {@link MessagePlace}.
 */
interface MessagePlaceProps {
  /** The id by which a button is described by the message. */
  readonly id: string;

  /** The props of the form message. */
  readonly message: FormMessageProps;

  /** Whether the place never gets lower than it was, because buttons stand under it. */
  readonly keepsHeight: boolean;
}

/**
 * The props of {@link PageButton}: its own ones, and the look and the text of a shared button. A button whose item can
 * lose its name on the page, because a form stands there, gets its whole name as `aria-label` in place of `itemNameId`.
 */
export interface PageButtonProps extends Pick<ButtonProps, "variant" | "size" | "children" | "aria-label"> {
  /** The library page. */
  readonly page: LibraryPage;

  /** The name of the button as a place that takes focus. */
  readonly place: LibraryPlace;

  /** The id of the element with the name of the item, for a button the page has more than once. */
  readonly itemNameId?: string | undefined;

  /** Does what the button says; nothing for a button that is unavailable. */
  readonly onPress: (() => void) | undefined;
}

/**
 * The place of the message of a form. While the two buttons of a conflict stand under it, it stays as high as its
 * highest message was, so the button that was pressed does not move when a long text turns into "Saving…".
 *
 * @param props - The id, the message, and whether the place keeps its height.
 * @returns The place with the message.
 */
const MessagePlace = ({ id, message, keepsHeight }: MessagePlaceProps) => {
  const placeRef = useRef<HTMLDivElement>(null);

  useLayoutEffect(() => {
    const place = placeRef.current;
    if (place !== null) {
      place.style.minHeight = keepsHeight ? `${String(place.getBoundingClientRect().height)}px` : "";
    }
  });

  return (
    <div ref={placeRef} id={id}>
      <FormMessage {...message} />
    </div>
  );
};

/**
 * The frame of every form of the library: a native form without the checks of the browser, named by its title line,
 * with the fields, then "Save" and "Cancel", and the message of the form under them. Enter in a field submits too.
 * While a request of the form runs the form is busy and its buttons are unavailable and keep focus; the fields are not
 * touched. After a refusal that "Save" cannot answer, "Save" is unavailable and described by the message, and the two
 * choices of a conflict stand under the message. Every message and the choices stand under "Save" and "Cancel", so
 * those two never move. An answer comes into the window together with its choices: see {@link useAnswerInSight}.
 *
 * @param props - The title, what the save gives the frame, and the fields.
 * @returns The form.
 */
export const ItemForm = ({ title, form, children, isWide = false }: ItemFormProps) => {
  const { t } = useTranslation("library");
  const id = useId();
  const [titleId, messageId] = [`${id}-title`, `${id}-message`];
  const { formRef, isWaiting, isBlocked, message, choice, onSubmit, onCancel } = form;

  const answerRef = useAnswerInSight<HTMLDivElement>(message, isWaiting, () => [formRef.current]);

  const submit = (event: SubmitEvent<HTMLFormElement>): void => {
    event.preventDefault();
    onSubmit();
  };

  return (
    <form
      ref={formRef}
      className={isWide ? styles["wide"] : styles["form"]}
      aria-labelledby={titleId}
      aria-busy={isWaiting}
      noValidate
      onSubmit={submit}
    >
      <p id={titleId} className={styles["title"]}>
        {title}
      </p>
      {children}
      <div className={styles["buttons"]}>
        <PrimaryButton
          type="submit"
          aria-disabled={isWaiting || isBlocked}
          aria-describedby={isBlocked ? messageId : undefined}
        >
          {t("action.save")}
        </PrimaryButton>
        <Button variant="tonal" aria-disabled={isWaiting} onClick={onCancel}>
          {t("action.cancel")}
        </Button>
      </div>
      <div ref={answerRef}>
        <MessagePlace id={messageId} message={message} keepsHeight={choice !== undefined} />
        {choice === undefined ? null : <ConflictBlock choice={choice} isWaiting={isWaiting} />}
      </div>
    </form>
  );
};

/**
 * A button of the library page outside the open form or question. It is a place that takes focus, it is unavailable
 * without an action and while a request of the page runs, and every press goes through the one function that knows what
 * is open. An unavailable button keeps focus and its place in the order of the Tab key.
 *
 * @param props - The page, the place, the look and the text of the button, the name of the item and the action.
 * @returns The button, named by its text and then by the item when there is one.
 */
export const PageButton = ({ page, place, itemNameId, onPress, ...look }: PageButtonProps) => {
  const id = page.focus.idOf(place);
  const isWaiting = useIsWaiting(page);

  return (
    <Button
      {...look}
      id={id}
      aria-labelledby={itemNameId === undefined ? undefined : `${id} ${itemNameId}`}
      aria-disabled={isWaiting || onPress === undefined}
      onClick={() => {
        if (onPress !== undefined) {
          page.openPart.press(onPress);
        }
      }}
    />
  );
};
