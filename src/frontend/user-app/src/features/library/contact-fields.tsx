import type { RefObject } from "react";
import type { ContactField, ContactFormValues, FieldGroupProps } from "./item-values";

interface ContactInputs {
  readonly type: RefObject<HTMLSelectElement | null>;
  readonly label: RefObject<HTMLInputElement | null>;
  readonly value: RefObject<HTMLInputElement | null>;
}

/**
 * The fields of a contact, without behaviour yet.
 */
export const ContactFields = (_props: FieldGroupProps<ContactFormValues, ContactField, ContactInputs>) => null;
