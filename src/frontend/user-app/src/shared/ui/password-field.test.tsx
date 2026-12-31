import { createRef } from "react";
import { expect, test } from "vitest";
import { userEvent } from "vitest/browser";
import type { Locator } from "vitest/browser";
import { render } from "vitest-browser-react";
import { PasswordField } from "./password-field";

const label = "Password";
const showLabel = "Show password";
const errorText = "Use at least 12 characters.";
const hintText = "At least 12 characters.";
const typedPassword = "correct horse battery staple";
const longPassword = "a long pasted password ".repeat(20);

/**
 * What a password shown as text carries, so that the keyboard of a phone neither changes nor learns it: the name of
 * each attribute as the page holds it, and its value.
 */
const shownGuards = [
  ["autocapitalize", "none"],
  ["autocorrect", "off"],
  ["spellcheck", "false"],
] as const;

/**
 * Expects a hidden password: an input of type `password` that carries none of the guards of a shown one.
 *
 * @param input - The password input.
 */
const expectHiddenWithNoGuard = async (input: Locator): Promise<void> => {
  await expect.element(input).toHaveAttribute("type", "password");
  for (const [name] of shownGuards) {
    await expect.element(input).not.toHaveAttribute(name);
  }
};

test("a password field starts hidden", async () => {
  const screen = await render(<PasswordField label={label} showLabel={showLabel} />);

  await expect.element(screen.getByLabelText(label, { exact: true })).toHaveAttribute("type", "password");
  await expect.element(screen.getByRole("checkbox", { name: showLabel })).not.toBeChecked();
});

test("ticking Show password makes the password readable", async () => {
  const screen = await render(<PasswordField label={label} showLabel={showLabel} />);
  const input = screen.getByLabelText(label, { exact: true });
  const show = screen.getByRole("checkbox", { name: showLabel });

  await userEvent.fill(input, typedPassword);
  await userEvent.click(show);

  await expect.element(show).toBeChecked();
  await expect.element(input).toHaveAttribute("type", "text");
  await expect.element(input).toHaveValue(typedPassword);

  await userEvent.click(show);

  await expect.element(show).not.toBeChecked();
  await expect.element(input).toHaveAttribute("type", "password");
  await expect.element(input).toHaveValue(typedPassword);
});

test("a shown password carries the three guards against the keyboard, and a hidden one carries none", async () => {
  const screen = await render(<PasswordField label={label} showLabel={showLabel} />);
  const input = screen.getByLabelText(label, { exact: true });
  const show = screen.getByRole("checkbox", { name: showLabel });

  await expectHiddenWithNoGuard(input);

  await userEvent.click(show);

  await expect.element(input).toHaveAttribute("type", "text");
  for (const [name, value] of shownGuards) {
    await expect.element(input).toHaveAttribute(name, value);
  }

  await userEvent.click(show);

  await expectHiddenWithNoGuard(input);
});

test("a password field has no maxLength", async () => {
  const screen = await render(<PasswordField label={label} showLabel={showLabel} />);
  const input = screen.getByLabelText(label, { exact: true });

  await userEvent.fill(input, longPassword);

  await expect.element(input).toHaveValue(longPassword);
  await expect.element(input).not.toHaveAttribute("maxlength");
});

test("a password field shows the error and the hint of its base", async () => {
  const screen = await render(<PasswordField label={label} showLabel={showLabel} error={errorText} hint={hintText} />);
  const input = screen.getByLabelText(label, { exact: true });

  await expect.element(input).toHaveAttribute("aria-invalid", "true");
  await expect.element(input).toHaveAccessibleDescription(`${errorText} ${hintText}`);
  expect(input.element().getAttribute("aria-describedby")).toBe(
    `${screen.getByText(errorText).element().id} ${screen.getByText(hintText).element().id}`,
  );
  await expect.element(screen.getByRole("checkbox", { name: showLabel })).not.toHaveAttribute("aria-invalid");
});

test("native attributes and a passed ref reach the password input", async () => {
  const ref = createRef<HTMLInputElement>();
  const screen = await render(
    <PasswordField label={label} showLabel={showLabel} ref={ref} autoComplete="new-password" required />,
  );
  const input = screen.getByLabelText(label, { exact: true });

  await expect.element(input).toHaveAttribute("autocomplete", "new-password");
  await expect.element(input).toBeRequired();
  expect(ref.current).toBe(input.element());
});
