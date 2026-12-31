import { createRef } from "react";
import { expect, test, vi } from "vitest";
import { userEvent } from "vitest/browser";
import { render } from "vitest-browser-react";
import { TextField } from "./text-field";

const label = "E-mail address";
const otherLabel = "Work e-mail address";
const errorText = "Enter a valid e-mail address, such as name@example.com.";
const hintText = "We send the confirmation link to this address.";
const typedValue = "name@example.com";

const lineStrong = "rgb(200, 205, 213)";
const blue = "rgb(11, 98, 196)";
const red = "rgb(192, 48, 61)";

/**
 * Reads the computed border color of an element, from its top edge.
 *
 * @param element - The rendered element.
 * @returns The CSS `border-top-color` value, for example `rgb(200, 205, 213)`.
 */
const borderColorOf = (element: Element): string => getComputedStyle(element).borderTopColor;

test("a text field binds its label to its input", async () => {
  const screen = await render(<TextField label={label} />);
  const input = screen.getByRole("textbox", { name: label });

  await expect.element(input).toBeVisible();
  expect(screen.getByText(label).element().getAttribute("for")).toBe(input.element().id);
  await expect.element(input).not.toHaveAttribute("aria-invalid");
  await expect.element(input).not.toHaveAttribute("aria-describedby");
});

test("a text field has no placeholder", async () => {
  const screen = await render(<TextField label={label} />);
  const input = screen.getByRole("textbox", { name: label });

  await expect.element(input).toBeVisible();
  await expect.element(input).not.toHaveAttribute("placeholder");
});

test("an error marks the input invalid and describes it", async () => {
  const screen = await render(<TextField label={label} error={errorText} />);
  const input = screen.getByRole("textbox", { name: label });

  await expect.element(input).toHaveAttribute("aria-invalid", "true");
  await expect.element(input).toHaveAttribute("aria-describedby", screen.getByText(errorText).element().id);
  await expect.element(input).toHaveAccessibleDescription(errorText);
});

test("the error line comes before the hint line", async () => {
  const screen = await render(<TextField label={label} hint={hintText} error={errorText} />);
  const input = screen.getByRole("textbox", { name: label });

  await expect.element(input).toBeVisible();
  const errorLine = screen.getByText(errorText).element();
  const hintLine = screen.getByText(hintText).element();

  expect(errorLine.id).not.toBe("");
  expect(hintLine.id).not.toBe("");
  await expect.element(input).toHaveAttribute("aria-describedby", `${errorLine.id} ${hintLine.id}`);
  expect(errorLine.compareDocumentPosition(hintLine) & Node.DOCUMENT_POSITION_FOLLOWING).toBe(
    Node.DOCUMENT_POSITION_FOLLOWING,
  );
});

test("the hint stays while an error is shown", async () => {
  const screen = await render(<TextField label={label} hint={hintText} />);
  const input = screen.getByRole("textbox", { name: label });

  await expect.element(input).toHaveAccessibleDescription(hintText);
  await expect.element(input).not.toHaveAttribute("aria-invalid");

  await screen.rerender(<TextField label={label} hint={hintText} error={errorText} />);

  await expect.element(screen.getByText(errorText)).toBeVisible();
  await expect.element(screen.getByText(hintText)).toBeVisible();
  await expect.element(input).toHaveAccessibleDescription(`${errorText} ${hintText}`);
});

test("without errorAlertKey the error line is no live region", async () => {
  const screen = await render(<TextField label={label} error={errorText} />);
  const errorLine = screen.getByText(errorText);

  await expect.element(errorLine).toBeVisible();
  await expect.element(errorLine).not.toHaveAttribute("role");
  await expect.element(errorLine).not.toHaveAttribute("aria-live");
  expect(screen.getByRole("alert").elements()).toHaveLength(0);
});

test("a new errorAlertKey makes a new alert element", async () => {
  const screen = await render(<TextField label={label} error={errorText} errorAlertKey={1} />);
  const alert = screen.getByRole("alert");

  await expect.element(alert).toHaveTextContent(errorText);
  const first = alert.element();

  await screen.rerender(<TextField label={label} error={errorText} errorAlertKey={1} />);

  expect(alert.element()).toBe(first);

  await screen.rerender(<TextField label={label} error={errorText} errorAlertKey={2} />);

  await expect.element(alert).toHaveTextContent(errorText);
  expect(alert.element()).not.toBe(first);
  expect(first.isConnected).toBe(false);
  await expect.element(screen.getByRole("textbox", { name: label })).toHaveAccessibleDescription(errorText);
});

test("native attributes reach the input", async () => {
  const onChange = vi.fn();
  const screen = await render(
    <TextField
      label={label}
      id="email"
      type="email"
      autoComplete="username"
      inputMode="email"
      required
      onChange={onChange}
    />,
  );
  const input = screen.getByRole("textbox", { name: label });

  await expect.element(input).toHaveAttribute("id", "email");
  await expect.element(input).toHaveAttribute("type", "email");
  await expect.element(input).toHaveAttribute("autocomplete", "username");
  await expect.element(input).toHaveAttribute("inputmode", "email");
  await expect.element(input).toBeRequired();

  await userEvent.fill(input, typedValue);

  await expect.element(input).toHaveValue(typedValue);
  expect(onChange).toHaveBeenCalled();
});

test("a passed ref reaches the input", async () => {
  const ref = createRef<HTMLInputElement>();
  const screen = await render(<TextField label={label} ref={ref} />);
  const input = screen.getByRole("textbox", { name: label });

  await expect.element(input).toBeVisible();
  ref.current?.focus();

  await expect.element(input).toHaveFocus();
  expect(ref.current).toBe(input.element());
});

test("a text field has the look of the form parts: a blue border under the pointer, a red one with an error", async () => {
  const screen = await render(
    <>
      <TextField label={label} hint={hintText} />
      <TextField label={otherLabel} error={errorText} />
    </>,
  );
  const calm = screen.getByRole("textbox", { name: label, exact: true });
  const failed = screen.getByRole("textbox", { name: otherLabel, exact: true });

  await expect.element(calm).toBeVisible();
  expect(borderColorOf(calm.element())).toBe(lineStrong);
  expect(borderColorOf(failed.element())).toBe(red);
  expect(getComputedStyle(screen.getByText(errorText).element()).color).toBe(red);
  for (const text of [label, hintText, errorText]) {
    expect(getComputedStyle(screen.getByText(text, { exact: true }).element()).overflowWrap).toBe("anywhere");
  }

  await userEvent.hover(calm);

  await expect.poll(() => borderColorOf(calm.element())).toBe(blue);

  await userEvent.hover(failed);

  await expect.poll(() => borderColorOf(failed.element())).toBe(red);
  await expect.poll(() => borderColorOf(calm.element())).toBe(lineStrong);
});
