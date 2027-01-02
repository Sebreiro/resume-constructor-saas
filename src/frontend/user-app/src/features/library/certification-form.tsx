import { useRef } from "react";
import type { ChangeEvent, RefObject } from "react";
import { useAddCertification, useEditCertification } from "@/api";
import type { CertificationResponseDto } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { TextField } from "@/shared/ui";
import { CertificationText } from "./certification-view";
import { DateField, DateGroup, dateValueOf } from "./date-fields";
import type { DateValue } from "./date-fields";
import {
  checkLaterDate,
  checkOptionalDate,
  checkOptionalLine,
  checkOptionalWebLink,
  checkRequiredLine,
  errorsOf,
  writtenDateOf,
  writtenLinkOf,
} from "./field-rules";
import { dateTexts, lineTexts, linkTexts, useFieldErrorText } from "./field-texts";
import type { FieldTexts } from "./field-texts";
import type { ItemKind } from "./item-kind";
import type { OpenItemProps } from "./library-page";
import { toSingleLine } from "./item-values";
import type { FieldGroupProps } from "./item-values";
import { KindForm } from "./kind-form";
import { libraryKinds } from "./library-kinds";
import { libraryLimits } from "./library-limits";
import styles from "./library-fields.module.css";
import { WebLinkField } from "./web-link";

/**
 * The fields of a certification in the order of the form, by the names of their members in the request body. The error
 * of a date belongs to its year field.
 */
const certificationFields = ["name", "issuer", "issued", "expires", "link"] as const;

type CertificationField = (typeof certificationFields)[number];

/**
 * What the fields of a certification hold, as the user typed it.
 */
interface CertificationFormValues extends Readonly<Record<"name" | "issuer" | "link", string>> {
  /** The issue date. */
  readonly issued: DateValue;

  /** The expiry date. */
  readonly expires: DateValue;
}

const certificationValuesOf = (stored?: CertificationResponseDto): CertificationFormValues => ({
  name: stored?.name ?? "",
  issuer: stored?.issuer ?? "",
  issued: dateValueOf(stored?.issued),
  expires: dateValueOf(stored?.expires),
  link: stored?.link ?? "",
});

const isSameDate = (one: DateValue, other: DateValue): boolean => one.month === other.month && one.year === other.year;

/**
 * Turns values into the members of a request. A value that is not given makes no member.
 */
const toCertificationRequest = (values: CertificationFormValues) => {
  const issuer = toSingleLine(values.issuer);
  const [issued, expires] = [writtenDateOf(values.issued), writtenDateOf(values.expires)];
  const link = writtenLinkOf(values.link);
  return {
    name: toSingleLine(values.name),
    ...(issuer === "" ? {} : { issuer }),
    ...(issued === undefined ? {} : { issued }),
    ...(expires === undefined ? {} : { expires }),
    ...(link === undefined ? {} : { link }),
  };
};

const certificationTexts: FieldTexts<CertificationField, CertificationFormValues> = {
  name: lineTexts("certificationRequired"),
  issuer: lineTexts(),
  issued: ({ issued }) => dateTexts(issued),
  expires: ({ expires }) => dateTexts({ ...expires, tooEarly: "expiresBeforeIssued" }),
  link: linkTexts(),
};

type CertificationFieldsProps = FieldGroupProps<CertificationFormValues, CertificationField>;

/**
 * One of the two dates under a line of its own, which tells its month and its year from those of the other one.
 */
const NamedDate = ({
  name,
  label,
  values: { [name]: value },
  inputs: { [name]: yearRef },
  lineOf,
  onChange,
}: CertificationFieldsProps & { readonly name: "issued" | "expires"; readonly label: string }) => {
  const { t } = useTranslation("library");

  return (
    <DateGroup label={label}>
      <DateField
        monthLabel={t("field.month")}
        yearLabel={t("field.year")}
        isRequired={false}
        value={value}
        line={lineOf(name)}
        yearRef={yearRef}
        onChange={(date) => {
          onChange({ [name]: date }, [name]);
        }}
      />
    </DateGroup>
  );
};

/**
 * The fields of a certification. Only its name has to be there.
 */
const CertificationFields = (props: CertificationFieldsProps) => {
  const { values, inputs, lineOf, onChange } = props;
  const { name: nameRef, issuer: issuerRef, link: linkRef } = inputs;
  const { t } = useTranslation("library");
  const lineProps = (field: "name" | "issuer" | "link") => ({
    value: values[field],
    ...lineOf(field),
    onChange: ({ target }: ChangeEvent<HTMLInputElement>) => {
      onChange({ [field]: target.value }, [field]);
    },
  });

  return (
    <div className={styles["fields"]}>
      <TextField
        ref={nameRef}
        {...lineProps("name")}
        label={t("field.certificationName")}
        required
        autoComplete="off"
      />
      <TextField ref={issuerRef} {...lineProps("issuer")} label={t("field.issuerOptional")} autoComplete="off" />
      <NamedDate {...props} name="issued" label={t("field.issuedOptional")} />
      <NamedDate {...props} name="expires" label={t("field.expiresOptional")} />
      <WebLinkField ref={linkRef} {...lineProps("link")} label={t("field.linkOptional")} />
    </div>
  );
};

const certificationKind: ItemKind<CertificationResponseDto, CertificationFormValues, CertificationField> = {
  place: libraryKinds.certification,
  fields: certificationFields,
  newTitle: "certifications.new",
  editTitle: "certifications.edit",
  isHeaded: false,
  valuesOf: certificationValuesOf,
  isSame: (values, certification) => {
    const stored = certificationValuesOf(certification);
    const isSameLine = (["name", "issuer", "link"] as const).every((field) => values[field] === stored[field]);
    return isSameLine && isSameDate(values.issued, stored.issued) && isSameDate(values.expires, stored.expires);
  },
  requestOf: toCertificationRequest,
  check: ({ name, issuer, issued, expires, link }) =>
    errorsOf({
      name: checkRequiredLine(name, libraryLimits.name),
      issuer: checkOptionalLine(issuer, libraryLimits.name),
      issued: checkOptionalDate(issued),
      expires: checkLaterDate(expires, issued),
      link: checkOptionalWebLink(link),
    }),
  savedText: ({ name, issuer, issued, expires, link }) => (
    <CertificationText name={name} issuer={issuer} issued={issued} expires={expires} link={link} />
  ),
  useErrorText: () => useFieldErrorText(certificationTexts),
  useFields: () => {
    const nameRef: RefObject<HTMLInputElement | null> = useRef(null);
    const issuerRef: RefObject<HTMLInputElement | null> = useRef(null);
    const issuedRef: RefObject<HTMLInputElement | null> = useRef(null);
    const expiresRef: RefObject<HTMLInputElement | null> = useRef(null);
    const linkRef: RefObject<HTMLInputElement | null> = useRef(null);
    const inputs = { name: nameRef, issuer: issuerRef, issued: issuedRef, expires: expiresRef, link: linkRef };
    return { inputs, draw: (state) => <CertificationFields inputs={inputs} {...state} /> };
  },
  useCalls: () => {
    const [addCertification, editCertification] = [useAddCertification(), useEditCertification()];
    return {
      add: (values, libraryId) => addCertification({ data: { libraryId, ...toCertificationRequest(values) } }),
      edit: (values, { id, version }) =>
        editCertification({ certificationId: id, data: { version, ...toCertificationRequest(values) } }),
    };
  },
};

/**
 * The form of a certification, a new one or a stored one: its name, who issued it, its two dates and its link.
 *
 * @param props - The page and the name of the form.
 * @returns The form.
 */
export const CertificationForm = (props: OpenItemProps) => <KindForm {...props} kind={certificationKind} />;
