import { expect, test } from "vitest";
import { render } from "vitest-browser-react";
import { FieldErrorLine } from "./field-error-line";
import { NarrowTextField } from "./narrow-text-field";

const label = "Start year";
const errorText = "Enter the year you started.";

/**
 * Builds the field beside its error line, as a screen renders them.
 *
 * @param error - The text of the error; the field has none when absent.
 * @returns The field and the line.
 */
const fieldWith = (error?: string) => (
  <>
    <NarrowTextField label={label} inputMode="numeric" errorId={error === undefined ? undefined : "line"} />
    <FieldErrorLine id="line" text={error} alertKey={undefined} />
  </>
);

test("a narrow field binds its label to its input and passes the native attributes on", async () => {
  const screen = await render(fieldWith());
  const input = screen.getByRole("textbox", { name: label });

  await expect.element(input).toHaveAttribute("inputmode", "numeric");
  await expect.element(input).not.toHaveAttribute("aria-invalid");
  await expect.element(input).not.toHaveAttribute("aria-describedby");
});

test("with an errorId the input is invalid, has a red border and is described by the line of the screen", async () => {
  const screen = await render(fieldWith(errorText));
  const input = screen.getByRole("textbox", { name: label });

  await expect.element(input).toHaveAttribute("aria-invalid", "true");
  await expect.element(input).toHaveAccessibleDescription(errorText);
  expect(getComputedStyle(input.element()).borderTopColor).toBe("rgb(192, 48, 61)");
  expect(screen.getByText(errorText).elements()).toHaveLength(1);

  await screen.rerender(fieldWith());

  await expect.element(input).not.toHaveAttribute("aria-invalid");
  await expect.element(input).not.toHaveAccessibleDescription();
});
