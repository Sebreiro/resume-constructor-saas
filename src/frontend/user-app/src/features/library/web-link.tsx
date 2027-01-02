import { useTranslation } from "@/shared/i18n";
import { TextField } from "@/shared/ui";
import type { TextFieldProps } from "@/shared/ui";
import type { FieldGroupProps } from "./item-values";

/**
 * The field of the address of a web page. Its hint says that the app adds `https://`. It is a plain text input with
 * the keyboard for addresses, because the browser changes what is typed into an address input.
 *
 * @param props - The props of a text field without the hint. `autoComplete` is off unless it is given.
 * @returns The field.
 */
export const WebLinkField = (props: Omit<TextFieldProps, "hint">) => {
  const { t } = useTranslation("library");

  return (
    <TextField
      autoComplete="off"
      {...props}
      inputMode="url"
      autoCapitalize="none"
      spellCheck={false}
      hint={t("link.hint")}
    />
  );
};

/**
 * The field of the link of an item, which may stay empty: of a project and of a certification.
 *
 * @param props - The values, the inputs, the error lines and the change handler of a group with a link.
 * @returns The field.
 */
export const LinkField = ({
  values,
  inputs: { link: linkRef },
  lineOf,
  onChange,
}: FieldGroupProps<{ readonly link: string }, "link">) => {
  const { t } = useTranslation("library");

  return (
    <WebLinkField
      ref={linkRef}
      label={t("field.linkOptional")}
      value={values.link}
      {...lineOf("link")}
      onChange={({ target }) => {
        onChange({ link: target.value }, ["link"]);
      }}
    />
  );
};
