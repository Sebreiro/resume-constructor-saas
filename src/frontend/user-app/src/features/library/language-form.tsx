import { useRef } from "react";
import type { RefObject } from "react";
import { useAddSpokenLanguage, useEditSpokenLanguage } from "@/api";
import type { LanguageLevel, SpokenLanguageResponseDto } from "@/api";
import { requiredError } from "@/shared/forms";
import { useTranslation } from "@/shared/i18n";
import { SelectField, TextField } from "@/shared/ui";
import { checkRequiredLine, errorsOf } from "./field-rules";
import { generalTexts, lineTexts, useFieldErrorText } from "./field-texts";
import type { FieldTexts } from "./field-texts";
import type { ItemKind } from "./item-kind";
import { toSingleLine } from "./item-values";
import type { FieldGroupProps } from "./item-values";
import { KindForm } from "./kind-form";
import { languageLevels, levelOf, useLevelText } from "./language-levels";
import { LanguageText } from "./language-view";
import styles from "./library-fields.module.css";
import { libraryKinds } from "./library-kinds";
import { libraryLimits } from "./library-limits";
import type { OpenItemProps } from "./library-page";

/**
 * The fields of a language in the order of the form, by the names of their members in the request body.
 */
const languageFields = ["name", "level"] as const;

type LanguageField = (typeof languageFields)[number];

/**
 * What the fields of a language hold.
 */
interface LanguageFormValues {
  /** The name, as the user typed it. */
  readonly name: string;

  /** The chosen level; nothing while "Choose a level" is chosen, which is no level. */
  readonly level: LanguageLevel | undefined;
}

/**
 * The elements of the fields of a language.
 */
interface LanguageInputs {
  /** The input of the name. */
  readonly name: RefObject<HTMLInputElement | null>;

  /** The select of the level. */
  readonly level: RefObject<HTMLSelectElement | null>;
}

const languageValuesOf = (stored?: SpokenLanguageResponseDto): LanguageFormValues => ({
  name: stored?.name ?? "",
  level: levelOf(stored?.level ?? ""),
});

/**
 * Turns checked values into the members of a request. A form without a level passes no check, so it gets here only by a
 * mistake in the code, and then nothing is sent.
 */
const toLanguageRequest = ({ name, level }: LanguageFormValues) => {
  if (level === undefined) {
    throw new Error("A language is sent with its level.");
  }
  return { name: toSingleLine(name), level };
};

/**
 * The texts of the field errors of a language. Every error of the level asks for a level.
 */
const languageTexts: FieldTexts<LanguageField> = {
  name: lineTexts("languageRequired"),
  level: {
    ...generalTexts,
    keys: { ...generalTexts.keys, Required: "levelRequired", Invalid: "levelRequired" },
  },
};

/**
 * The fields of a language: its name, and its level as a select of the browser. "Choose a level" stands first and can
 * be chosen again.
 */
const LanguageFields = ({
  values,
  inputs: { name: nameRef, level: levelRef },
  lineOf,
  onChange,
}: FieldGroupProps<LanguageFormValues, LanguageField, LanguageInputs>) => {
  const { t } = useTranslation("library");
  const levelText = useLevelText();
  const levelOptions = languageLevels.map((level) => (
    <option key={level} value={level}>
      {levelText(level)}
    </option>
  ));

  return (
    <div className={styles["fields"]}>
      <TextField
        ref={nameRef}
        label={t("field.languageName")}
        required
        autoComplete="off"
        value={values.name}
        {...lineOf("name")}
        onChange={({ target }) => {
          onChange({ name: target.value }, ["name"]);
        }}
      />
      <SelectField
        ref={levelRef}
        label={t("field.level")}
        hint={t("hint.level")}
        required
        autoComplete="off"
        value={values.level ?? ""}
        {...lineOf("level")}
        onChange={({ target }) => {
          onChange({ level: levelOf(target.value) }, ["level"]);
        }}
      >
        <option value="">{t("level.none")}</option>
        {levelOptions}
      </SelectField>
    </div>
  );
};

const languageKind: ItemKind<SpokenLanguageResponseDto, LanguageFormValues, LanguageField> = {
  place: libraryKinds.language,
  fields: languageFields,
  newTitle: "languages.new",
  editTitle: "languages.edit",
  isHeaded: false,
  valuesOf: languageValuesOf,
  isSame: ({ name, level }, language) => {
    const stored = languageValuesOf(language);
    return name === stored.name && level === stored.level;
  },
  requestOf: ({ name, level }) => ({ name: toSingleLine(name), level }),
  check: ({ name, level }) =>
    errorsOf({
      name: checkRequiredLine(name, libraryLimits.name),
      level: level === undefined ? requiredError : undefined,
    }),
  savedText: ({ name, level }) => <LanguageText name={name} level={level} />,
  useErrorText: () => useFieldErrorText(languageTexts),
  useFields: () => {
    const nameRef: RefObject<HTMLInputElement | null> = useRef(null);
    const levelRef: RefObject<HTMLSelectElement | null> = useRef(null);
    const inputs = { name: nameRef, level: levelRef };
    return { inputs, draw: (state) => <LanguageFields inputs={inputs} {...state} /> };
  },
  useCalls: () => {
    const [addLanguage, editLanguage] = [useAddSpokenLanguage(), useEditSpokenLanguage()];
    return {
      add: (values, libraryId) => addLanguage({ data: { libraryId, ...toLanguageRequest(values) } }),
      edit: (values, { id, version }) =>
        editLanguage({ spokenLanguageId: id, data: { version, ...toLanguageRequest(values) } }),
    };
  },
};

/**
 * The form of a language, a new one or a stored one: its name and its level.
 *
 * @param props - The page and the name of the form.
 * @returns The form.
 */
export const LanguageForm = (props: OpenItemProps) => <KindForm {...props} kind={languageKind} />;
