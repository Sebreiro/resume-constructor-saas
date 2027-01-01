import { createRef } from "react";
import { expect, test, vi } from "vitest";
import { userEvent } from "vitest/browser";
import { render } from "vitest-browser-react";
import { SelectField } from "./index";
import type { SelectFieldProps } from "./index";

const label = "Start month";
const errorText = "This value is not accepted.";
const hintText = "Choose the month you started in.";

const lineStrong = "rgb(200, 205, 213)";
const blue = "rgb(11, 98, 196)";
const red = "rgb(192, 48, 61)";

/**
 * Renders the field with two choices in a column of 320 px.
 *
 * @param props - The props of the field beside its label and its choices.
 * @returns The rendered screen and the locator of the select, found by its role and the label.
 */
const renderField = async (props: Omit<SelectFieldProps, "label" | "children"> = {}) => {
  const fieldWith = (more: typeof props) => (
    <div style={{ width: "320px" }}>
      <SelectField label={label} {...more}>
        <option value="">No month</option>
        <option value="3">March</option>
      </SelectField>
    </div>
  );
  const screen = await render(fieldWith(props));
  return {
    screen,
    select: screen.getByRole("combobox", { name: label, exact: true }),
    change: (more: typeof props) => screen.rerender(fieldWith(more)),
  };
};

test("a select field is named by its label", async () => {
  const { screen, select } = await renderField();

  await expect.element(select).toBeVisible();
  await expect.element(screen.getByText(label)).toHaveAttribute("for", select.element().id);
  expect(select.element().tagName).toBe("SELECT");
  await expect.element(select).not.toHaveAttribute("aria-describedby");
});

test("a select field is described by its error line first and its hint line second", async () => {
  const { screen, select, change } = await renderField({ hint: hintText });

  await expect.element(select).toHaveAccessibleDescription(hintText);

  await change({ hint: hintText, error: errorText });

  await expect.element(select).toHaveAccessibleDescription(`${errorText} ${hintText}`);
  const [errorBox, hintBox] = [errorText, hintText].map((text) =>
    screen.getByText(text).element().getBoundingClientRect(),
  );
  expect(errorBox?.top).toBeGreaterThanOrEqual(select.element().getBoundingClientRect().bottom);
  expect(hintBox?.top).toBeGreaterThanOrEqual(errorBox?.bottom ?? Infinity);
});

test("a select field is marked invalid with an error", async () => {
  const { select, change } = await renderField();

  await expect.element(select).not.toHaveAttribute("aria-invalid");

  await change({ error: errorText });

  await expect.element(select).toHaveAttribute("aria-invalid", "true");
});

test("a select field makes its error line an alert only with an alert key", async () => {
  const { screen, change } = await renderField({ error: errorText });

  await expect.element(screen.getByText(errorText)).toBeVisible();
  expect(screen.getByRole("alert").elements()).toHaveLength(0);

  await change({ error: errorText, errorAlertKey: 1 });

  await expect.element(screen.getByRole("alert")).toHaveTextContent(errorText);
  const first = screen.getByRole("alert").element();

  await change({ error: errorText, errorAlertKey: 2 });

  await expect.element(screen.getByRole("alert")).toHaveTextContent(errorText);
  expect(first.isConnected).toBe(false);
});

test("a select field passes native attributes and the ref to the select", async () => {
  const onChange = vi.fn();
  const ref = createRef<HTMLSelectElement>();
  const { select } = await renderField({ id: "start-month", name: "startMonth", className: "extra", onChange, ref });

  await expect.element(select).toHaveAttribute("id", "start-month");
  await expect.element(select).toHaveAttribute("name", "startMonth");
  await expect.element(select).toHaveClass("extra");
  expect(ref.current).toBe(select.element());

  await userEvent.selectOptions(select, "March");

  await expect.element(select).toHaveValue("3");
  expect(onChange).toHaveBeenCalledOnce();
});

test("a select field is as wide as its column and 40 px high, in the look of the text field", async () => {
  const { select } = await renderField();
  await expect.element(select).toBeVisible();
  const box = select.element().getBoundingClientRect();
  const style = getComputedStyle(select.element());

  expect([box.width, box.height]).toEqual([320, 40]);
  expect([style.backgroundColor, style.borderTopWidth, style.borderTopLeftRadius, style.fontSize]).toEqual([
    "rgb(255, 255, 255)",
    "1px",
    "6px",
    "15px",
  ]);
});

test("the edge of a select field is blue under the pointer and stays red with an error", async () => {
  const { select, change } = await renderField();
  const edge = () => getComputedStyle(select.element()).borderTopColor;

  await expect.poll(edge).toBe(lineStrong);
  await userEvent.hover(select);
  await expect.poll(edge).toBe(blue);

  await change({ error: errorText });

  await expect.poll(edge).toBe(red);
  await userEvent.unhover(select);
  await expect.poll(edge).toBe(red);
});
