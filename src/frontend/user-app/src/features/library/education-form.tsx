import { useRef } from "react";
import type { RefObject } from "react";
import { useAddEducation, useEditEducation } from "@/api";
import type { EducationResponseDto } from "@/api";
import { unsentDatedTextOf, useDatedText } from "./dated-text";
import { EducationFields, educationTexts } from "./education-fields";
import {
  checkEducation,
  educationFields,
  educationFormValues,
  isSameEducation,
  toEducationRequest,
} from "./education-values";
import type { EducationField, EducationFormValues } from "./education-values";
import { EducationText } from "./education-view";
import { useFieldErrorText } from "./field-texts";
import type { ItemFields, ItemKind } from "./item-kind";
import { KindForm } from "./kind-form";
import { libraryKinds } from "./library-kinds";
import type { OpenItemProps } from "./library-page";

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
  requestOf: (values) => ({ ...toEducationRequest(values), ...unsentDatedTextOf(values) }),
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
