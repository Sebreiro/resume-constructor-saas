import { useId } from "react";
import type { ReactNode, SubmitEvent } from "react";
import { useTranslation } from "@/shared/i18n";
import { Button, FormMessage, PrimaryButton } from "@/shared/ui";
import type { ButtonProps } from "@/shared/ui";
import styles from "./item-form.module.css";
import type { ItemFormState, LibraryPage } from "./use-item-save";
import type { LibraryPlace } from "./use-library-focus";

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
}

/**
 * The props of {@link PageButton}: its own ones, and the look and the text of a shared button.
 */
export interface PageButtonProps extends Pick<ButtonProps, "variant" | "size" | "children"> {
  /** The library page. */
  readonly page: LibraryPage;

  /** The name of the button as a place that takes focus. */
  readonly place: LibraryPlace;

  /** The id of the element with the name of the item, for a button the page has more than once. */
  readonly itemNameId?: string;

  /** Does what the button says. */
  readonly onPress: () => void;
}

/**
 * The frame of every form of the library: a native form without the checks of the browser, named by its title line,
 * with the fields, then "Save" and "Cancel", and the message of the form under them. Enter in a field submits too.
 * While the save runs the form is busy and its two buttons are unavailable and keep focus; the fields are not touched.
 *
 * @param props - The title, what the save gives the frame, and the fields.
 * @returns The form.
 */
export const ItemForm = ({ title, form, children }: ItemFormProps) => {
  const { t } = useTranslation("library");
  const titleId = useId();
  const { formRef, isSaving, message, onSubmit, onCancel } = form;

  const submit = (event: SubmitEvent<HTMLFormElement>): void => {
    event.preventDefault();
    onSubmit();
  };

  return (
    <form
      ref={formRef}
      className={styles["form"]}
      aria-labelledby={titleId}
      aria-busy={isSaving}
      noValidate
      onSubmit={submit}
    >
      <p id={titleId} className={styles["title"]}>
        {title}
      </p>
      {children}
      <div className={styles["buttons"]}>
        <PrimaryButton type="submit" aria-disabled={isSaving}>
          {t("action.save")}
        </PrimaryButton>
        <Button variant="tonal" aria-disabled={isSaving} onClick={onCancel}>
          {t("action.cancel")}
        </Button>
      </div>
      <FormMessage {...message} />
    </form>
  );
};

/**
 * A button of the library page outside the open form or question. It is a place that takes focus, it is unavailable
 * while a request of the page runs, and every press goes through the one function that knows what is open.
 *
 * @param props - The page, the place, the look and the text of the button, the name of the item and the action.
 * @returns The button, named by its text and then by the item when there is one.
 */
export const PageButton = ({ page, place, itemNameId, onPress, ...look }: PageButtonProps) => {
  const id = page.focus.idOf(place);

  return (
    <Button
      {...look}
      id={id}
      aria-labelledby={itemNameId === undefined ? undefined : `${id} ${itemNameId}`}
      aria-disabled={page.openPart.isWaiting}
      onClick={() => {
        page.openPart.press(onPress);
      }}
    />
  );
};
