import { useRef, useState } from "react";
import type { RefObject } from "react";
import { expect, test, vi } from "vitest";
import { page, userEvent } from "vitest/browser";
import { render } from "vitest-browser-react";
import { useErrorLines } from "@/shared/forms";
import { I18nProvider, setLanguage } from "@/shared/i18n";
import type { StoredDates } from "@/shared/library-view";
import {
  DateField,
  DateGroup,
  DateRange,
  dateRangeFields,
  dateRangeValuesOf,
  dateValueOf,
  emptyDateRange,
  isSameDateRange,
  toDateRangeRequest,
} from "./date-fields";
import type { DateRangeValues } from "./date-fields";
import { checkDateRange } from "./field-rules";
import { dateRangeTexts, dateTexts, useFieldErrorText } from "./field-texts";

const box = "I study here now";

const texts = {
  yearMissing: "Enter the year too, or choose “No month”.",
  endForBox: `Enter the year it ended, or tick “${box}”. If you do not know the end, remove the start.`,
  startForBox: `Enter the year it started, or untick “${box}”.`,
  yearInvalid: "Enter a year from 1900 to 2100.",
  endBeforeStart: "The end is before the start. Check both dates.",
};

const hint = "Give a year, with a month if you know it. An end alone is enough when only that date matters.";

/**
 * The texts of two dates beside the box of an education entry.
 */
const rangeTexts = dateRangeTexts("field.studiesHere");

/**
 * The props of {@link DatesForm}.
 */
interface DatesFormProps {
  readonly stored: StoredDates;

  readonly onSaved: (request: StoredDates) => void;
}

/**
 * The smallest form with two dates that may be missing.
 */
const DatesForm = ({ stored, onSaved }: DatesFormProps) => {
  const [values, setValues] = useState(() => dateRangeValuesOf(stored));
  const startRef: RefObject<HTMLInputElement | null> = useRef(null);
  const endRef: RefObject<HTMLInputElement | null> = useRef(null);
  const inputs = { start: startRef, end: endRef };
  const errorText = useFieldErrorText(rangeTexts);
  const { show, hide, lineOf } = useErrorLines(dateRangeFields, inputs, (date, error) =>
    errorText(date, error, values),
  );

  return (
    <>
      <DateRange
        values={values}
        inputs={inputs}
        lineOf={lineOf}
        boxLabel={box}
        onChange={(change, changed) => {
          setValues({ ...values, ...change });
          changed.forEach(hide);
        }}
      />
      <button
        onClick={() => {
          if (!show(checkDateRange(values))) {
            onSaved(toDateRangeRequest(values));
          }
        }}
      >
        Save
      </button>
    </>
  );
};

/**
 * Renders the two dates in a column.
 *
 * @param stored - The stored dates the form starts with.
 * @param widthPx - The width of the column.
 * @returns What was saved, and the lines that are shown.
 */
const renderDates = async (stored: StoredDates = {}, widthPx = 400) => {
  const onSaved = vi.fn<(request: StoredDates) => void>();
  const { container } = await render(
    <I18nProvider>
      <div style={{ width: `${String(widthPx)}px` }}>
        <DatesForm stored={stored} onSaved={onSaved} />
      </div>
    </I18nProvider>,
  );
  return { onSaved, container };
};

const startMonth = page.getByRole("combobox", { name: "Start month", exact: true });

const startYear = page.getByLabelText("Start year", { exact: true });

const endMonth = page.getByRole("combobox", { name: "End month", exact: true });

const endYear = page.getByLabelText("End year", { exact: true });

const goesOn = page.getByRole("checkbox", { name: box, exact: true });

const save = page.getByRole("button", { name: "Save", exact: true });

const rectOf = (locator: { readonly element: () => Element }): DOMRect => locator.element().getBoundingClientRect();

test("is a group with its line as the name and its hint as the description", async () => {
  const { container } = await renderDates();
  const group = page.getByRole("group", { name: "Dates (optional)", exact: true });

  await expect.element(group).toHaveAccessibleDescription(hint);
  expect(Array.from(container.querySelectorAll("label"), ({ textContent }) => textContent)).toEqual([
    "Start month",
    "Start year",
    box,
    "End month",
    "End year",
  ]);
  const line = page.getByText("Dates (optional)", { exact: true });
  await expect.element(line).toHaveStyle({ fontSize: "15px", fontWeight: "700" });
  await expect.element(page.getByText(hint, { exact: true })).toHaveStyle({ fontSize: "13px", fontWeight: "400" });
  expect(rectOf(page.getByText(hint)).top - rectOf(line).bottom).toBe(4);
  expect(rectOf(page.getByText("Start month")).top - rectOf(page.getByText(hint)).bottom).toBe(16);
});

test("asks for no date: no field is required and nothing is ticked", async () => {
  await renderDates();

  await expect.element(goesOn).not.toBeChecked();
  await expect.element(goesOn).toHaveAttribute("autocomplete", "off");
  for (const field of [startMonth, startYear, endMonth, endYear]) {
    await expect.element(field).toHaveValue("");
    await expect.element(field).not.toBeRequired();
    await expect.element(field).toHaveAttribute("autocomplete", "off");
  }
  for (const year of [startYear, endYear]) {
    await expect.element(year).toHaveAttribute("inputmode", "numeric");
  }
});

test.for([
  ["no dates", {}],
  ["from, to", { start: "2012", end: "2016-06" }],
  ["an end alone", { end: "2016-06" }],
  ["a start that goes on", { start: "2021" }],
] as const)("opens stored dates and saves the same ones: %s", async ([, stored]) => {
  const { onSaved } = await renderDates(stored);

  await expect.element(goesOn).toHaveProperty("checked", "start" in stored && !("end" in stored));
  await save.click();

  await expect.poll(() => onSaved.mock.calls).toEqual([[stored]]);
  await expect.element(page.getByRole("alert")).not.toBeInTheDocument();
});

/**
 * What a user fills in, and the lines that "Save" shows then.
 */
interface RefusedDates {
  readonly name: string;

  readonly typed: Partial<DateRangeValues>;

  readonly start?: keyof typeof texts;

  readonly end?: keyof typeof texts;
}

const refusedDates: readonly RefusedDates[] = [
  { name: "a start, no end, no box", typed: { startYear: "2021" }, end: "endForBox" },
  { name: "the box, no start", typed: { goesOn: true }, start: "startForBox" },
  { name: "an end before the start", typed: { startYear: "2016", endYear: "2012" }, end: "endBeforeStart" },
  { name: "a start month alone", typed: { startMonth: "March" }, start: "yearMissing" },
  { name: "a start month with the box", typed: { startMonth: "March", goesOn: true }, start: "yearMissing" },
  { name: "an end month after a start", typed: { startYear: "2012", endMonth: "June" }, end: "yearMissing" },
  {
    name: "years that are none",
    typed: { startYear: "1899", endYear: "20x1" },
    start: "yearInvalid",
    end: "yearInvalid",
  },
];

/**
 * Fills in the fields as a user does. A month is given by its name.
 */
const fill = async ({
  startMonth: from,
  startYear: first,
  endMonth: to,
  endYear: last,
  goesOn: isTicked,
}: Partial<DateRangeValues>) => {
  await userEvent.fill(startYear, first ?? "");
  await userEvent.selectOptions(startMonth, from ?? "No month");
  await userEvent.fill(endYear, last ?? "");
  await userEvent.selectOptions(endMonth, to ?? "No month");
  if (isTicked === true) {
    await goesOn.click();
  }
};

test.for(refusedDates)("refuses $name, under the right date", async ({ typed, start, end }) => {
  const { onSaved } = await renderDates();
  await fill(typed);

  await save.click();

  await expect.element(start === undefined ? endYear : startYear).toHaveFocus();
  for (const [year, text] of [
    [startYear, start],
    [endYear, end],
  ] as const) {
    if (text !== undefined) {
      await expect.element(year).toHaveAccessibleDescription(texts[text]);
      await expect.element(year).toHaveAttribute("aria-invalid", "true");
    } else if (year.query() !== null) {
      await expect.element(year).not.toHaveAccessibleDescription();
    }
  }
  expect(onSaved).not.toHaveBeenCalled();
});

test("names the box in the active language, as the form shows it", async () => {
  await renderDates({ start: "2021" });
  await goesOn.click();
  await save.click();
  await setLanguage("es");

  await expect
    .element(page.getByText("Escribe el año en que terminó o marca «Estudio aquí actualmente».", { exact: false }))
    .toBeVisible();
});

test("the box takes the lines of both dates away, and a date takes its own away", async () => {
  await renderDates();
  await fill({ startYear: "1899", endYear: "1899" });
  await save.click();

  await userEvent.selectOptions(startMonth, "March");

  await expect.element(startYear).not.toHaveAccessibleDescription();
  await expect.element(endYear).toHaveAccessibleDescription(texts.yearInvalid);
  await save.click();
  await expect.element(startYear).toHaveAccessibleDescription(texts.yearInvalid);

  await goesOn.click();
  await expect.element(startYear).not.toHaveAccessibleDescription();
  await goesOn.click();

  await expect.element(endYear).not.toHaveAccessibleDescription();
});

test("the end fields leave while the box is ticked, and what was typed in them comes back", async () => {
  const { onSaved } = await renderDates({ start: "2012", end: "2016-06" });

  await goesOn.click();
  await expect.element(endMonth).not.toBeInTheDocument();
  await expect.element(endYear).not.toBeInTheDocument();
  await save.click();
  await expect.poll(() => onSaved.mock.calls).toEqual([[{ start: "2012" }]]);
  await goesOn.click();

  await expect.element(endMonth).toHaveDisplayValue("June");
  await expect.element(endYear).toHaveValue("2016");
});

test.for(["en", "es"] as const)("in a column of 238 px the year drops and the line wraps, in %s", async (language) => {
  const { container } = await renderDates({ start: "2021" }, 238);
  await goesOn.click();
  await save.click();
  await setLanguage(language);
  const line = page.getByText(language === "en" ? /^Enter the year it ended/u : /^Escribe el año en que terminó/u);
  await expect.element(line).toBeVisible();
  const [month, year] = [...container.querySelectorAll("select, input[inputmode]")]
    .slice(2)
    .map((field) => field.getBoundingClientRect());

  expect([year?.left, year?.width]).toEqual([month?.left, 96]);
  expect(year?.top).toBeGreaterThan(month?.bottom ?? Infinity);
  expect(rectOf(line).width).toBe(238);
  expect(rectOf(line).height).toBeGreaterThan(40);
  expect(container.scrollWidth).toBe(container.clientWidth);
});

test("the end counts as a change only while it is in the form", () => {
  const ticked = { ...emptyDateRange, startYear: "2021", goesOn: true };

  expect(isSameDateRange({ ...ticked, endYear: "2022" }, ticked)).toBe(true);
  expect(isSameDateRange({ ...ticked, startMonth: "01" }, ticked)).toBe(false);
  expect(isSameDateRange({ ...ticked, goesOn: false }, ticked)).toBe(false);
  expect(isSameDateRange({ ...emptyDateRange, endYear: "2022" }, emptyDateRange)).toBe(false);
});

test("null and a missing date are no date", () => {
  expect(dateRangeValuesOf({ start: null, end: null })).toEqual(emptyDateRange);
  expect(dateRangeValuesOf(undefined)).toEqual(emptyDateRange);
  expect(dateValueOf(null)).toEqual({ month: "", year: "" });
  expect(dateValueOf("2024-03")).toEqual({ month: "03", year: "2024" });
});

/**
 * A date of its own that may be missing, with the short labels.
 */
const SingleDate = () => {
  const [value, setValue] = useState(() => dateValueOf("2024-03"));
  const errorText = useFieldErrorText({ issued: dateTexts(value) });
  const yearRef: RefObject<HTMLInputElement | null> = useRef(null);

  return (
    <DateGroup label="Issue date (optional)">
      <DateField
        monthLabel="Month"
        yearLabel="Year"
        isRequired={false}
        value={value}
        line={{ error: errorText("issued", { code: value.year === "" ? "Required" : "Invalid" }, {}) }}
        yearRef={yearRef}
        onChange={setValue}
      />
    </DateGroup>
  );
};

test("a single date stands in a group of its own, with the labels and the line of its form", async () => {
  await render(<SingleDate />, { wrapper: I18nProvider });
  const group = page.getByRole("group", { name: "Issue date (optional)", exact: true });
  const [month, year] = [group.getByLabelText("Month", { exact: true }), group.getByLabelText("Year", { exact: true })];

  await expect.element(group).not.toHaveAccessibleDescription();
  await expect.element(month).toHaveDisplayValue("March");
  await userEvent.fill(year, "");
  await expect.element(year).toHaveAccessibleDescription(texts.yearMissing);
  await userEvent.fill(year, "soon");

  await expect.element(year).toHaveAccessibleDescription(texts.yearInvalid);
  await expect.element(month).toHaveDisplayValue("March");
});
