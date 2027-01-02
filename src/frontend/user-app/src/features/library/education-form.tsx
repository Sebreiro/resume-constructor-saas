import { useRef } from "react";
import type { RefObject } from "react";
import { useAddEducation, useEditEducation } from "@/api";
import type { EducationResponseDto } from "@/api";
import type { FieldErrorsOf } from "@/shared/forms";
import { useTranslation } from "@/shared/i18n";
import { TextField } from "@/shared/ui";
import {
  checkDatedText,
  DatedTextFields,
  datedTextFields,
  datedTextValuesOf,
  isSameDatedText,
  toDatedTextRequest,
  useDatedText,
} from "./dated-text";
import type { DatedTextField, DatedTextFieldsProps, DatedTextInputs, DatedTextValues } from "./dated-text";
import { EducationText } from "./education-view";
import { checkOptionalLine, checkRequiredLine, errorsOf } from "./field-rules";
import { dateRangeTexts, formattedTexts, lineTexts, useFieldErrorText } from "./field-texts";
import type { FieldTexts } from "./field-texts";
import type { ItemFields, ItemKind } from "./item-kind";
import { toSingleLine } from "./item-values";
import type { FieldGroupProps } from "./item-values";
import { KindForm } from "./kind-form";
import styles from "./library-fields.module.css";
import { libraryKinds } from "./library-kinds";
import { libraryLimits } from "./library-limits";
import type { OpenItemProps } from "./library-page";
import { LocationField } from "./role-fields";

const lineFields = ["qualification", "institution", "location"] as const;

type LineField = (typeof lineFields)[number];

const educationFields = [...lineFields, ...datedTextFields] as const;

type EducationField = LineField | DatedTextField;

interface EducationFormValues extends Readonly<Record<LineField, string>>, DatedTextValues {}

const educationTexts = {
  qualification: lineTexts("qualificationRequired"),
  institution: lineTexts("institutionRequired"),
  location: lineTexts(),
  ...dateRangeTexts("field.studiesHere"),
  ...formattedTexts(),
} as const satisfies FieldTexts<EducationField, DatedTextValues>;

const educationFormValues = (education?: EducationResponseDto): EducationFormValues => ({
  qualification: education?.qualification ?? "",
  institution: education?.institution ?? "",
  location: education?.location ?? "",
  ...datedTextValuesOf(education),
});

const isSameEducation = (values: EducationFormValues, education: EducationResponseDto | undefined): boolean => {
  const stored = educationFormValues(education);
  return lineFields.every((field) => values[field] === stored[field]) && isSameDatedText(values, stored);
};

const toEducationRequest = (values: EducationFormValues) => {
  const location = toSingleLine(values.location);
  return {
    qualification: toSingleLine(values.qualification),
    institution: toSingleLine(values.institution),
    ...(location === "" ? {} : { location }),
    ...toDatedTextRequest(values),
  };
};

const checkEducation = (values: EducationFormValues): FieldErrorsOf<EducationField> =>
  errorsOf({
    qualification: checkRequiredLine(values.qualification, libraryLimits.name),
    institution: checkRequiredLine(values.institution, libraryLimits.name),
    location: checkOptionalLine(values.location, libraryLimits.name),
    ...checkDatedText(values),
  });

/**
 * The elements of the fields of an education entry.
 */
type EducationInputs = Readonly<Record<LineField, RefObject<HTMLInputElement | null>>> & DatedTextInputs;

/**
 * The props of {@link EducationFields}.
 */
type EducationFieldsProps = FieldGroupProps<EducationFormValues, EducationField, EducationInputs> &
  Pick<DatedTextFieldsProps, "handleRef" | "onEnter">;

/**
 * The fields of an education entry: the qualification, the institution, the location, the dates with "I study here now"
 * and the details. Only the first two have to be there.
 */
const EducationFields = (props: EducationFieldsProps) => {
  const { values, inputs, lineOf, onChange } = props;
  const { qualification: qualificationRef, institution: institutionRef } = inputs;
  const { t } = useTranslation("library");

  return (
    <div className={styles["fields"]}>
      <TextField
        ref={qualificationRef}
        label={t("field.qualification")}
        hint={t("hint.qualification")}
        required
        autoComplete="off"
        value={values.qualification}
        {...lineOf("qualification")}
        onChange={({ target }) => {
          onChange({ qualification: target.value }, ["qualification"]);
        }}
      />
      <TextField
        ref={institutionRef}
        label={t("field.institution")}
        required
        autoComplete="off"
        value={values.institution}
        {...lineOf("institution")}
        onChange={({ target }) => {
          onChange({ institution: target.value }, ["institution"]);
        }}
      />
      <LocationField {...props} />
      <DatedTextFields {...props} boxLabel={t("field.studiesHere")} textLabel={t("field.detailsOptional")} />
    </div>
  );
};

const useEducationFields = (): ItemFields<EducationFormValues, EducationField> => {
  const qualificationRef: RefObject<HTMLInputElement | null> = useRef(null);
  const institutionRef: RefObject<HTMLInputElement | null> = useRef(null);
  const locationRef: RefObject<HTMLInputElement | null> = useRef(null);
  const { inputs: datedInputs, handleRef, settle } = useDatedText();
  const inputs = {
    qualification: qualificationRef,
    institution: institutionRef,
    location: locationRef,
    ...datedInputs,
  };

  return {
    inputs,
    settle,
    draw: (state, save) => <EducationFields {...state} inputs={inputs} handleRef={handleRef} onEnter={save} />,
  };
};

const educationKind: ItemKind<EducationResponseDto, EducationFormValues, EducationField> = {
  place: libraryKinds.education,
  fields: educationFields,
  newTitle: "education.new",
  editTitle: "education.edit",
  isHeaded: false,
  isWide: true,
  valuesOf: educationFormValues,
  isSame: isSameEducation,
  requestOf: (values) => ({ ...toEducationRequest(values), isLinkTyped: values.isLinkTyped }),
  check: checkEducation,
  savedText: (education) => <EducationText education={education} />,
  useErrorText: () => useFieldErrorText(educationTexts),
  useFields: useEducationFields,
  useCalls: () => {
    const [addEducation, editEducation] = [useAddEducation(), useEditEducation()];
    return {
      add: (values, libraryId) => addEducation({ data: { libraryId, ...toEducationRequest(values) } }),
      edit: (values, { id, version }) =>
        editEducation({ educationId: id, data: { version, ...toEducationRequest(values) } }),
    };
  },
};

/**
 * The form of an education entry, a new one or a stored one: the qualification, the institution, the location, the
 * dates and the details.
 *
 * @param props - The page and the name of the form.
 * @returns The form.
 */
export const EducationForm = (props: OpenItemProps) => <KindForm {...props} kind={educationKind} />;
