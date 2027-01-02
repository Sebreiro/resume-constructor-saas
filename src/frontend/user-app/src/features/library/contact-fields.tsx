import type { ChangeEvent, RefObject } from "react";
import { useTranslation } from "@/shared/i18n";
import { SelectField, TextField } from "@/shared/ui";
import type { TextFieldProps } from "@/shared/ui";
import { contactKindNames } from "./contact-kinds";
import { contactKinds, contactValueKinds } from "./item-values";
import type { ContactField, ContactFormValues, ContactValueKind, FieldGroupProps } from "./item-values";
import styles from "./library-fields.module.css";
import { WebLinkField } from "./web-link";

/**
 * The elements of the fields of a contact.
 */
export interface ContactInputs {
  /** The select of the kind. */
  readonly type: RefObject<HTMLSelectElement | null>;

  /** The input of the label, which is on the page for the kind "Other" only. */
  readonly label: RefObject<HTMLInputElement | null>;

  /** The input of the address or the number. */
  readonly value: RefObject<HTMLInputElement | null>;
}

/**
 * The props of {@link ContactFields}.
 */
export type ContactFieldsProps = FieldGroupProps<ContactFormValues, ContactField, ContactInputs>;

/**
 * The attributes of the input of each kind of value that is no address of a web page. The input is a plain text input
 * for all of them, because the browser changes what is typed into an e-mail input, and a change of the kind has to keep
 * it.
 */
const valueAttributes: Readonly<Record<Exclude<ContactValueKind, "link">, Partial<TextFieldProps>>> = {
  email: { inputMode: "email", autoComplete: "email", autoCapitalize: "none", spellCheck: false },
  phone: { inputMode: "tel", autoComplete: "tel" },
};

/**
 * The field of the address or the number. Its label, its keyboard and its hint follow the kind of the contact.
 */
const ValueField = ({ values, inputs: { value: valueRef }, lineOf, onChange }: ContactFieldsProps) => {
  const { t } = useTranslation("library");
  const { t: accountText } = useTranslation("account");
  const kind = contactValueKinds[values.type];
  const field = {
    ref: valueRef,
    required: true,
    value: values.value,
    ...lineOf("value"),
    onChange: ({ target }: ChangeEvent<HTMLInputElement>) => {
      onChange({ value: target.value }, ["value"]);
    },
  };

  return kind === "link" ? (
    <WebLinkField {...field} label={t("field.link")} autoComplete="url" />
  ) : (
    <TextField
      {...field}
      {...valueAttributes[kind]}
      label={kind === "email" ? accountText("field.email") : t("field.phone")}
    />
  );
};

/**
 * The fields of a contact: the kind, the label for the kind "Other" only, and the address or the number. A change of
 * the kind keeps what was typed in both fields, and takes every error line away, because other rules hold then.
 *
 * @param props - The values, the inputs, the error lines and the change handler.
 * @returns The fields.
 */
export const ContactFields = (props: ContactFieldsProps) => {
  const { values, inputs, lineOf, onChange } = props;
  const { type: typeRef, label: labelRef } = inputs;
  const { t } = useTranslation("library");

  return (
    <div className={styles["fields"]}>
      <SelectField
        ref={typeRef}
        label={t("field.contactKind")}
        required
        autoComplete="off"
        value={values.type}
        {...lineOf("type")}
        onChange={({ target }) => {
          const type = contactKinds.find((kind) => kind === target.value);
          onChange(type === undefined ? {} : { type }, ["type", "label", "value"]);
        }}
      >
        {contactKinds.map((kind) => (
          <option key={kind} value={kind}>
            {t(`contactKind.${contactKindNames[kind]}`)}
          </option>
        ))}
      </SelectField>
      {values.type === "Other" ? (
        <TextField
          ref={labelRef}
          label={t("field.contactLabel")}
          required
          autoComplete="off"
          value={values.label}
          {...lineOf("label")}
          onChange={({ target }) => {
            onChange({ label: target.value }, ["label"]);
          }}
        />
      ) : null}
      <ValueField {...props} />
    </div>
  );
};
