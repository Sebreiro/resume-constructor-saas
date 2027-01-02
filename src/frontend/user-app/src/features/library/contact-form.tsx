import { useRef } from "react";
import type { RefObject } from "react";
import { useAddContact, useEditContact } from "@/api";
import type { ContactResponseDto } from "@/api";
import { TextLink } from "@/shared/ui";
import { ContactFields } from "./contact-fields";
import { contactLookOf, useContactName } from "./contact-kinds";
import { useFieldErrorText } from "./field-texts";
import styles from "./item-card.module.css";
import type { ItemKind } from "./item-kind";
import { contactFields, contactFormValues, toContactRequest } from "./item-values";
import type { ContactField, ContactFormValues } from "./item-values";
import { KindForm } from "./kind-form";
import { checkContact } from "./library-field-checks";
import { libraryKinds } from "./library-kinds";
import { contactTexts } from "./library-texts";
import type { OpenItemProps } from "./library-page";

/**
 * The props of {@link ContactText}.
 */
export interface ContactTextProps {
  /** The stored contact. */
  readonly contact: ContactResponseDto;
}

/**
 * The stored contact as its text: the kind, or for the kind "Other" the label of the user, and the value. The value is
 * a link in a new tab when {@link contactLookOf} allows it.
 *
 * @param props - The contact.
 * @returns The two lines.
 */
export const ContactText = ({ contact }: ContactTextProps) => {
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

const contactKind: ItemKind<ContactResponseDto, ContactFormValues, ContactField> = {
  place: libraryKinds.contact,
  fields: contactFields,
  newTitle: "contacts.new",
  editTitle: "contacts.edit",
  isHeaded: false,
  valuesOf: contactFormValues,
  isSame: (values, contact) => {
    const { type, label, value } = contactFormValues(contact);
    return values.type === type && values.value === value && (type !== "Other" || values.label === label);
  },
  requestOf: toContactRequest,
  check: checkContact,
  savedText: (contact) => <ContactText contact={contact} />,
  useErrorText: () => useFieldErrorText(contactTexts),
  useFields: () => {
    const typeRef: RefObject<HTMLSelectElement | null> = useRef(null);
    const labelRef: RefObject<HTMLInputElement | null> = useRef(null);
    const valueRef: RefObject<HTMLInputElement | null> = useRef(null);
    const inputs = { type: typeRef, label: labelRef, value: valueRef };
    return { inputs, draw: (state) => <ContactFields inputs={inputs} {...state} /> };
  },
  useCalls: () => {
    const [addContact, editContact] = [useAddContact(), useEditContact()];
    return {
      add: (values, libraryId) => addContact({ data: { libraryId, ...toContactRequest(values) } }),
      edit: (values, { id, version }) => editContact({ contactId: id, data: { version, ...toContactRequest(values) } }),
    };
  },
};

/**
 * The form of a contact, a new one or a stored one: the kind, the label for the kind "Other", and the address or the
 * number.
 *
 * @param props - The page and the name of the form.
 * @returns The form.
 */
export const ContactForm = (props: OpenItemProps) => <KindForm {...props} kind={contactKind} />;
