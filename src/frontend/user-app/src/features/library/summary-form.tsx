import { useRef } from "react";
import type { RefObject } from "react";
import { useAddSummary, useEditSummary } from "@/api";
import type { SummaryResponseDto } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { TextField } from "@/shared/ui";
import { checkOptionalLine, checkRequiredText, errorsOf } from "./field-rules";
import { formattedTexts, lineTexts, useFieldErrorText } from "./field-texts";
import type { FieldTexts } from "./field-texts";
import type { ItemFields, ItemKind } from "./item-kind";
import { toSingleLine } from "./item-values";
import { KindForm } from "./kind-form";
import type { OpenItemProps } from "./library-page";
import styles from "./library-fields.module.css";
import { libraryKinds } from "./library-kinds";
import { libraryLimits } from "./library-limits";
import { SummaryText } from "./summary-view";
import { isSameText, textFields, TextPart, textValuesOf, toTextRequest, useTextPart } from "./text-part";
import type { TextValues } from "./text-part";

/**
 * The fields of a summary in the order of the form, by the paths of their members in the request body.
 */
const summaryFields = [...textFields, "label"] as const;

type SummaryField = (typeof summaryFields)[number];

/**
 * What the fields of a summary hold, as the user typed it.
 */
interface SummaryFormValues extends TextValues {
  /** The label. */
  readonly label: string;
}

const summaryValuesOf = (stored?: SummaryResponseDto): SummaryFormValues => ({
  ...textValuesOf(stored?.runs),
  label: stored?.label ?? "",
});

/**
 * Turns values into the members of a request. A label of blanks is no label, and makes no member.
 */
const toSummaryRequest = (values: SummaryFormValues) => {
  const label = toSingleLine(values.label);
  return { runs: toTextRequest(values) ?? [], ...(label === "" ? {} : { label }) };
};

const summaryTexts: FieldTexts<SummaryField> = { ...formattedTexts("summaryRequired"), label: lineTexts() };

/**
 * The fields of a summary: the text first, because it is what the user came to write, and the label. The form enters
 * the text by its own way in, so the cursor of a long one is in the window.
 */
const useSummaryFields = (): ItemFields<SummaryFormValues, SummaryField> => {
  const { t } = useTranslation("library");
  const { inputs: textInputs, handleRef, settle, enter } = useTextPart();
  const labelRef: RefObject<HTMLInputElement | null> = useRef(null);
  const inputs = { ...textInputs, label: labelRef };

  return {
    inputs,
    settle,
    enter,
    draw: (state, save) => (
      <div className={styles["fields"]}>
        <TextPart {...state} inputs={inputs} handleRef={handleRef} label={t("field.summaryText")} onEnter={save} />
        <TextField
          ref={labelRef}
          label={t("field.summaryLabel")}
          hint={t("hint.summaryLabel")}
          autoComplete="off"
          value={state.values.label}
          {...state.lineOf("label")}
          onChange={({ target }) => {
            state.onChange({ label: target.value }, ["label"]);
          }}
        />
      </div>
    ),
  };
};

const summaryKind: ItemKind<SummaryResponseDto, SummaryFormValues, SummaryField> = {
  place: libraryKinds.summary,
  fields: summaryFields,
  newTitle: "summaries.new",
  editTitle: "summaries.edit",
  isHeaded: false,
  isWide: true,
  valuesOf: summaryValuesOf,
  isSame: (values, summary) => {
    const stored = summaryValuesOf(summary);
    return values.label === stored.label && isSameText(values, stored);
  },
  requestOf: (values) => ({ ...toSummaryRequest(values), isLinkTyped: values.isLinkTyped }),
  check: ({ runs, label }) => ({
    ...checkRequiredText(runs),
    ...errorsOf({ label: checkOptionalLine(label, libraryLimits.name) }),
  }),
  savedText: ({ label, runs }) => <SummaryText label={label} runs={runs} />,
  useErrorText: () => useFieldErrorText(summaryTexts),
  useFields: useSummaryFields,
  useCalls: () => {
    const [addSummary, editSummary] = [useAddSummary(), useEditSummary()];
    return {
      add: (values, libraryId) => addSummary({ data: { libraryId, ...toSummaryRequest(values) } }),
      edit: (values, { id, version }) => editSummary({ summaryId: id, data: { version, ...toSummaryRequest(values) } }),
    };
  },
};

/**
 * The form of a summary, a new one or a stored one: its text with bold words and links, and a label that only the user
 * sees.
 *
 * @param props - The page and the name of the form.
 * @returns The form.
 */
export const SummaryForm = (props: OpenItemProps) => <KindForm {...props} kind={summaryKind} />;
