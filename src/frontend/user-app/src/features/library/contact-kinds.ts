import type { ContactResponseDto } from "@/api";
import { isSafeWebLink } from "@/shared/formatted-text";
import { useTranslation } from "@/shared/i18n";
import { contactValueKinds } from "./item-values";
import type { ContactKind } from "./item-values";

/**
 * The name of each kind of contact, by the last part of its key `contactKind` in the `library` texts. Every kind of the
 * contract has an entry, so a new kind fails the type check until it has a text.
 */
export const contactKindNames = {
  Email: "email",
  Phone: "phone",
  LinkedIn: "linkedIn",
  GitHub: "gitHub",
  Website: "website",
  Other: "other",
} as const satisfies Readonly<Record<ContactKind, string>>;

/**
 * The name of a kind of contact in the `library` texts.
 */
export type ContactKindName = (typeof contactKindNames)[ContactKind];

/**
 * What a stored contact is read from, with a kind that may be newer than the app.
 */
export interface ShownContact {
  /** The kind, as the server names it. */
  readonly type: string;

  /** The address or the number. */
  readonly value: string;
}

/**
 * How the page shows a contact.
 */
export interface ContactLook {
  /** The name of the kind in the texts; "other" for a kind the app does not know. */
  readonly name: ContactKindName;

  /** The address the value links to; nothing when the value is plain text. */
  readonly href: string | undefined;
}

const isKnown = (type: string): type is ContactKind => Object.hasOwn(contactKindNames, type);

/**
 * Tells how the page shows a contact. Its value is a link only when the kind has a link address and the stored address
 * is one of a web page: an address with any other scheme, such as one that runs code when it is pressed, stays plain
 * text. An e-mail address, a phone number and the value of a kind the app does not know are plain text too.
 *
 * @param contact - The stored contact.
 * @returns The name of its kind and the address of its link.
 */
export const contactLookOf = ({ type, value }: ShownContact): ContactLook => {
  if (!isKnown(type)) {
    return { name: "other", href: undefined };
  }
  return {
    name: contactKindNames[type],
    href: contactValueKinds[type] === "link" && isSafeWebLink(value) ? value : undefined,
  };
};

/**
 * Gives the name of a contact as the page shows it and says it: its kind in the active language, or for the kind
 * "Other" the label of the user.
 *
 * @returns A function from a stored contact to its name.
 */
export const useContactName = (): ((contact: ShownContact & Pick<ContactResponseDto, "label">) => string) => {
  const { t } = useTranslation("library");

  return ({ label, ...contact }) => {
    const { name } = contactLookOf(contact);
    return (name === "other" ? label : undefined) ?? t(`contactKind.${name}`);
  };
};
