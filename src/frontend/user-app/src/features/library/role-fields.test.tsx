import { useRef, useState } from "react";
import type { SubmitEventHandler } from "react";
import { expect, test, vi } from "vitest";
import { userEvent } from "vitest/browser";
import { render } from "vitest-browser-react";
import { useErrorLines } from "@/shared/forms";
import { I18nProvider } from "@/shared/i18n";
import { useFieldErrorText } from "./field-texts";
import { roleFields, roleFormValues, toRoleRequest } from "./item-values";
import type { RoleFormValues, RoleRequest } from "./item-values";
import { checkRole } from "./library-field-checks";
import { roleTexts } from "./library-texts";
import { RoleFields } from "./role-fields";

const texts = {
  titleRequired: "Enter the title of the role.",
  startRequired: "Enter the year you started.",
  endRequired: "Enter the year you finished, or tick “I work here now”.",
  yearInvalid: "Enter a year from 1900 to 2100.",
  endBeforeStart: "The end is before the start. Check both dates.",
  nameTooLong: "This can have 200 characters at most.",
};

const englishMonths = [
  "January",
  "February",
  "March",
  "April",
  "May",
  "June",
  "July",
  "August",
  "September",
  "October",
  "November",
  "December",
];

/**
 * The props of {@link RoleForm}.
 */
interface RoleFormProps {
  /** What the fields hold at first. */
  readonly start: RoleFormValues;

  /** Called with the values of the request when every check passed. */
  readonly onRequest: (request: RoleRequest) => void;
}

/**
 * The smallest form of a role, put together as a page does it: the fields, the checks on a submit and the error lines.
 */
const RoleForm = ({ start, onRequest }: RoleFormProps) => {
  const [values, setValues] = useState(start);
  const titleRef = useRef<HTMLInputElement>(null);
  const locationRef = useRef<HTMLInputElement>(null);
  const startRef = useRef<HTMLInputElement>(null);
  const endRef = useRef<HTMLInputElement>(null);
  const inputs = { title: titleRef, location: locationRef, start: startRef, end: endRef };
  const fieldErrorText = useFieldErrorText(roleTexts);
  const lines = useErrorLines(roleFields, inputs, (field, error) => fieldErrorText(field, error, values));
  const submit: SubmitEventHandler<HTMLFormElement> = (event) => {
    event.preventDefault();
    if (!lines.show(checkRole(values))) {
      onRequest(toRoleRequest(values));
    }
  };

  return (
    <form noValidate onSubmit={submit}>
      <RoleFields
        values={values}
        inputs={inputs}
        lineOf={lines.lineOf}
        onChange={(change, changedFields) => {
          setValues((last) => ({ ...last, ...change }));
          changedFields.forEach(lines.hide);
        }}
      />
      <button type="submit">Save</button>
    </form>
  );
};

/**
 * Renders the form of a role in a column.
 *
 * @param start - What the fields hold at first; the values of a new role when absent.
 * @param widthPx - The width of the column.
 * @returns The screen, the locators of its fields, and what the form sent.
 */
const renderRole = async (start = roleFormValues(), widthPx = 400) => {
  const onRequest = vi.fn<(request: RoleRequest) => void>();
  const screen = await render(
    <I18nProvider>
      <div style={{ width: `${String(widthPx)}px` }}>
        <RoleForm start={start} onRequest={onRequest} />
      </div>
    </I18nProvider>,
  );
  return {
    onRequest,
    alerts: screen.getByRole("alert"),
    title: screen.getByLabelText("Role title", { exact: true }),
    location: screen.getByLabelText("Location (optional)", { exact: true }),
    startMonth: screen.getByRole("combobox", { name: "Start month", exact: true }),
    startYear: screen.getByLabelText("Start year", { exact: true }),
    worksHere: screen.getByRole("checkbox", { name: "I work here now", exact: true }),
    endMonth: screen.getByRole("combobox", { name: "End month", exact: true }),
    endYear: screen.getByLabelText("End year", { exact: true }),
    save: screen.getByRole("button", { name: "Save", exact: true }),
    textOf: (text: string) => screen.getByText(text, { exact: true }),
    labels: () => Array.from(screen.container.querySelectorAll("label"), ({ textContent }) => textContent),
  };
};

const boxOf = (locator: { readonly element: () => Element }): DOMRect => locator.element().getBoundingClientRect();

const storedRole = { title: "Senior engineer", start: "2021-03", end: "2023-06", location: "Lisbon" };

test("has the fields in the order of the contract with their labels", async () => {
  const { labels } = await renderRole();

  expect(labels()).toEqual([
    "Role title",
    "Location (optional)",
    "Start month",
    "Start year",
    "I work here now",
    "End month",
    "End year",
  ]);
});

test("starts with no month and an empty year", async () => {
  const role = await renderRole();

  for (const month of [role.startMonth, role.endMonth]) {
    await expect.element(month).toHaveDisplayValue("No month");
    const choices = Array.from(month.element().querySelectorAll("option"), ({ textContent }) => textContent);
    expect(choices).toEqual(["No month", ...englishMonths]);
  }
  for (const field of [role.title, role.location, role.startYear, role.endYear]) {
    await expect.element(field).toHaveValue("");
  }
  await expect.element(role.worksHere).not.toBeChecked();
});

test("hides the end fields while the box is ticked and brings back what was typed", async () => {
  const role = await renderRole();
  await userEvent.selectOptions(role.endMonth, "June");
  await userEvent.fill(role.endYear, "2023");

  await userEvent.click(role.worksHere);

  await expect.element(role.endMonth).not.toBeInTheDocument();
  await expect.element(role.endYear).not.toBeInTheDocument();

  await userEvent.click(role.worksHere);

  await expect.element(role.endMonth).toHaveDisplayValue("June");
  await expect.element(role.endYear).toHaveValue("2023");
});

test("stands month and year side by side and lets the year drop in a narrow column", async () => {
  const wide = await renderRole(roleFormValues(), 248);
  const [month, year] = [boxOf(wide.startMonth), boxOf(wide.startYear)];

  expect(year.top).toBe(month.top);
  expect(year.left - month.right).toBe(8);
  expect([month.width, year.width]).toEqual([144, 96]);
});

test("gives the month what a wide column has left, and drops the year under it in a column of 238 px", async () => {
  const wide = await renderRole(roleFormValues(), 400);
  expect([boxOf(wide.startMonth).width, boxOf(wide.startYear).width]).toEqual([296, 96]);
  wide.title.element().closest("form")?.parentElement?.style.setProperty("width", "238px");

  const [month, year] = [boxOf(wide.startMonth), boxOf(wide.startYear)];
  const yearLabel = boxOf(wide.textOf("Start year"));

  expect([month.width, year.width, year.left]).toEqual([238, 96, month.left]);
  expect(yearLabel.top - month.bottom).toBe(16);
});

test.each([400, 248, 238])("shows the error line of a date under both fields in a column of %i px", async (widthPx) => {
  const role = await renderRole(roleFormValues(), widthPx);

  await userEvent.click(role.save);

  await expect.element(role.startYear).toHaveAccessibleDescription(texts.startRequired);
  const [month, year, line] = [boxOf(role.startMonth), boxOf(role.startYear), boxOf(role.textOf(texts.startRequired))];
  expect(line.top).toBeGreaterThanOrEqual(year.bottom);
  expect(line.left - month.left).toBeLessThan(24);
  expect(line.right).toBeGreaterThan(month.left + 200);
});

test("stands one field 16 px under the other", async () => {
  const role = await renderRole();

  expect(boxOf(role.textOf("Location (optional)")).top - boxOf(role.title).bottom).toBe(16);
  expect(boxOf(role.textOf("Start month")).top - boxOf(role.location).bottom).toBe(16);
});

test("shows each error line under its field and describes the year by it", async () => {
  const role = await renderRole();

  await userEvent.click(role.save);

  await expect.element(role.title).toHaveAccessibleDescription(texts.titleRequired);
  await expect.element(role.startYear).toHaveAccessibleDescription(texts.startRequired);
  await expect.element(role.endYear).toHaveAccessibleDescription(texts.endRequired);
  for (const field of [role.title, role.startYear, role.endYear]) {
    await expect.element(field).toHaveAttribute("aria-invalid", "true");
  }
  for (const field of [role.location, role.startMonth, role.endMonth]) {
    await expect.element(field).not.toHaveAttribute("aria-invalid");
  }
  await expect.element(role.title).toHaveFocus();
  expect(boxOf(role.textOf(texts.startRequired)).top).toBeGreaterThanOrEqual(boxOf(role.startYear).bottom);
  expect(role.onRequest).not.toHaveBeenCalled();
});

test("tells a year that is none from an end before the start", async () => {
  const role = await renderRole({ ...roleFormValues(storedRole), startYear: "1899", endYear: "23" });

  await userEvent.click(role.save);

  await expect.element(role.startYear).toHaveAccessibleDescription(texts.yearInvalid);
  await expect.element(role.endYear).toHaveAccessibleDescription(texts.yearInvalid);

  await userEvent.fill(role.startYear, "2024");
  await userEvent.fill(role.endYear, "2023");
  await userEvent.click(role.save);

  await expect.element(role.endYear).toHaveAccessibleDescription(texts.endBeforeStart);
  await expect.element(role.startYear).not.toHaveAccessibleDescription();
});

test("runs no check while a user types or leaves a field", async () => {
  const role = await renderRole();

  await userEvent.type(role.title, " ");
  await userEvent.type(role.startYear, "18");
  await userEvent.tab();
  await userEvent.tab();

  for (const field of [role.title, role.startYear, role.endYear]) {
    await expect.element(field).not.toHaveAttribute("aria-invalid");
  }
  await expect.element(role.alerts).not.toBeInTheDocument();
});

test("a line leaves when its month or its year changes, and when the end is taken out of the form", async () => {
  const role = await renderRole();
  await userEvent.click(role.save);

  await userEvent.selectOptions(role.startMonth, "March");

  await expect.element(role.startYear).not.toHaveAttribute("aria-invalid");
  await expect.element(role.endYear).toHaveAttribute("aria-invalid", "true");

  await userEvent.click(role.worksHere);
  await userEvent.click(role.worksHere);

  await expect.element(role.endYear).not.toHaveAttribute("aria-invalid");
  await expect.element(role.title).toHaveAttribute("aria-invalid", "true");
});

test("keeps a pasted title whole and says that it is too long", async () => {
  const role = await renderRole(roleFormValues(storedRole));
  const pasted = "a".repeat(5000);

  await userEvent.fill(role.title, pasted);
  await userEvent.click(role.save);

  await expect.element(role.title).toHaveAccessibleDescription(texts.nameTooLong);
  await expect.element(role.title).toHaveValue(pasted);
  for (const field of [role.title, role.location, role.startYear, role.endYear]) {
    await expect.element(field).not.toHaveAttribute("maxlength");
  }
});

test("asks for the numeric keyboard for a year", async () => {
  const role = await renderRole();

  for (const year of [role.startYear, role.endYear]) {
    await expect.element(year).toHaveAttribute("inputmode", "numeric");
  }
});

test("says what has to be filled in, and asks the browser for no own words", async () => {
  const role = await renderRole();

  for (const field of [role.title, role.startYear, role.endYear]) {
    await expect.element(field).toBeRequired();
  }
  for (const field of [role.location, role.startMonth, role.endMonth]) {
    await expect.element(field).not.toBeRequired();
  }
  for (const field of [role.title, role.location, role.startMonth, role.startYear, role.endMonth, role.endYear]) {
    await expect.element(field).toHaveAttribute("autocomplete", "off");
  }
});

test("a typed role becomes the values of a request", async () => {
  const role = await renderRole();

  await userEvent.fill(role.title, "Senior engineer");
  await userEvent.fill(role.location, "Lisbon");
  await userEvent.selectOptions(role.startMonth, "March");
  await userEvent.fill(role.startYear, "2021");
  await userEvent.fill(role.endYear, "2023");
  await userEvent.click(role.save);

  expect(role.onRequest).toHaveBeenCalledExactlyOnceWith({
    title: "Senior engineer",
    location: "Lisbon",
    start: "2021-03",
    end: "2023",
  });
});
