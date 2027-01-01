import { useId, useRef } from "react";
import type { RefObject } from "react";
import { useAddContact, useDeleteContact, useEditContact } from "@/api";
import type { ContactResponseDto } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { TextLink } from "@/shared/ui";
import { ContactFields } from "./contact-fields";
import { contactLookOf, useContactName } from "./contact-kinds";
import { DeleteQuestion } from "./delete-question";
import { ItemActions } from "./item-actions";
import styles from "./item-card.module.css";
import { ItemForm } from "./item-form";
import { contactFields, contactFormValues, toContactRequest } from "./item-values";
import type { ContactFormValues } from "./item-values";
import { checkContact } from "./library-field-checks";
import { useLibraryTexts } from "./library-texts";
import { MoveProblem } from "./move-problem";
import type { ItemMoves } from "./use-item-order";
import { useItemSave } from "./use-item-save";
import type { LibraryPage } from "./use-item-save";
import type { OpenPart } from "./use-open-part";

/**
 * The props of {@link ContactForm}.
 */
export interface ContactFormProps {
  /** The library page. */
  readonly page: LibraryPage;

  /** The form, by the name of the button that opened it. */
  readonly part: OpenPart;
}

/**
 * The props of {@link ContactText}.
 */
interface ContactTextProps {
  /** The stored contact. */
  readonly contact: ContactResponseDto;
}

/**
 * The props of {@link ContactItem}.
 */
export interface ContactItemProps extends ContactTextProps {
  /** The library page. */
  readonly page: LibraryPage;

  /** What its move buttons do; nothing for the only contact, which has none. */
  readonly moves: ItemMoves | undefined;
}

const isSameContact = (values: ContactFormValues, contact: ContactResponseDto | undefined): boolean => {
  const { type, label, value } = contactFormValues(contact);
  return values.type === type && values.value === value && (type !== "Other" || values.label === label);
};

/**
 * The stored contact as its text: the kind, or for the kind "Other" the label of the user, and the value. The value is
 * a link in a new tab when {@link contactLookOf} allows it.
 *
 * @param props - The contact.
 * @returns The two lines.
 */
const ContactText = ({ contact }: ContactTextProps) => {
  const nameOf = useContactName();
  const { href } = contactLookOf(contact);

  return (
    <div>
      <p className={styles["label"]} dir="auto">
        {nameOf(contact)}
      </p>
      <p className={styles["value"]} dir="auto">
        {href === undefined ? (
          contact.value
        ) : (
          <TextLink href={href} newTab>
            {contact.value}
          </TextLink>
        )}
      </p>
    </div>
  );
};

/**
 * The form of a contact, a new one or a stored one: the kind, the label for the kind "Other", and the address or the
 * number. After an add focus goes back to the add button, because the next step is often another contact.
 *
 * @param props - The page and the name of the form.
 * @returns The form.
 */
export const ContactForm = ({ page, part }: ContactFormProps) => {
  const { t } = useTranslation("library");
  const { fieldErrorText } = useLibraryTexts();
  const addContact = useAddContact();
  const editContact = useEditContact();
  const typeRef: RefObject<HTMLSelectElement | null> = useRef(null);
  const labelRef: RefObject<HTMLInputElement | null> = useRef(null);
  const valueRef: RefObject<HTMLInputElement | null> = useRef(null);
  const inputs = { type: typeRef, label: labelRef, value: valueRef };
  const { form, ...fields } = useItemSave({
    page,
    part,
    fields: contactFields,
    inputs,
    find: ({ contacts }) => contacts.find(({ id }) => id === part.id),
    valuesOf: contactFormValues,
    isSame: isSameContact,
    requestOf: toContactRequest,
    savedText: (contact) => <ContactText contact={contact} />,
    check: checkContact,
    errorText: fieldErrorText,
    save: (values, version) =>
      part.id === undefined || version === undefined
        ? addContact({ data: { libraryId: page.library.libraryId, ...toContactRequest(values) } })
        : editContact({ contactId: part.id, data: { version, ...toContactRequest(values) } }),
    savedPlace: () => part,
  });

  return (
    <ItemForm title={t(part.spot === "add" ? "contacts.new" : "contacts.edit")} form={form}>
      <ContactFields inputs={inputs} {...fields} />
    </ItemForm>
  );
};

/**
 * One contact of the list: its text with its actions and under them the question before its delete, or its form in
 * their place. The text of a move of it stands last.
 *
 * @param props - The page, the contact and its moves.
 * @returns The list item.
 */
export const ContactItem = ({ page, contact, moves }: ContactItemProps) => {
  const { t } = useTranslation("library");
  const deleteContact = useDeleteContact();
  const nameId = useId();
  const item = { kind: "contact", id: contact.id } as const;
  const { part } = page.openPart;
  const own = part?.kind === item.kind && part.id === item.id ? part : undefined;

  return (
    <li className={styles["item"]}>
      {own?.spot === "edit" ? (
        <ContactForm page={page} part={own} />
      ) : (
        <div className={styles["row"]}>
          <div id={nameId} className={styles["text"]}>
            <ContactText contact={contact} />
          </div>
          <ItemActions page={page} item={item} nameId={nameId} moves={moves} canDelete />
        </div>
      )}
      {own?.spot === "delete" ? (
        <DeleteQuestion
          page={page}
          part={own}
          version={contact.version}
          question={t("delete.contact")}
          confirm={t("delete.confirmContact")}
          remove={(version) => deleteContact({ contactId: contact.id, params: { version } })}
        />
      ) : null}
      <MoveProblem page={page} place={{ ...item, spot: "edit" }} />
    </li>
  );
};
