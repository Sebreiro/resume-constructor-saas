import { createRef } from "react";
import type { ReactNode } from "react";
import { expect, test, vi } from "vitest";
import { userEvent } from "vitest/browser";
import { render } from "vitest-browser-react";
import { CheckboxField } from "./checkbox-field";

const labelStart = "I accept the";
const linkText = "Terms of Service";
const linkTarget = "#terms-of-service";
const accessibleName = `${labelStart} ${linkText}`;
const errorText = "Accept the terms to create an account.";

/**
 * The label of the checkbox under test: a text, then a link.
 */
const consentLabel: ReactNode = (
  <>
    {labelStart} <a href={linkTarget}>{linkText}</a>
  </>
);

test("a click on the label text ticks the checkbox", async () => {
  const screen = await render(<CheckboxField>{consentLabel}</CheckboxField>);
  const box = screen.getByRole("checkbox", { name: accessibleName });

  await expect.element(box).not.toBeChecked();
  await userEvent.click(screen.getByText(accessibleName), { position: { x: 4, y: 8 } });

  await expect.element(box).toBeChecked();
});

test("a click on a link inside the label does not tick the checkbox", async () => {
  const screen = await render(<CheckboxField>{consentLabel}</CheckboxField>);
  const box = screen.getByRole("checkbox", { name: accessibleName });

  await userEvent.click(screen.getByRole("link", { name: linkText }));

  await expect.poll(() => window.location.hash).toBe(linkTarget);
  await expect.element(box).not.toBeChecked();
  window.history.replaceState(null, "", window.location.pathname + window.location.search);
});

test("Space ticks the focused checkbox", async () => {
  const screen = await render(<CheckboxField>{consentLabel}</CheckboxField>);
  const box = screen.getByRole("checkbox", { name: accessibleName });

  await userEvent.tab();
  await expect.element(box).toHaveFocus();
  await userEvent.keyboard(" ");

  await expect.element(box).toBeChecked();
});

test("a checkbox error marks the box invalid and describes it", async () => {
  const screen = await render(<CheckboxField>{consentLabel}</CheckboxField>);
  const box = screen.getByRole("checkbox", { name: accessibleName });

  await expect.element(box).toBeVisible();
  await expect.element(box).not.toHaveAttribute("aria-invalid");
  await expect.element(box).not.toHaveAttribute("aria-describedby");

  await screen.rerender(<CheckboxField error={errorText}>{consentLabel}</CheckboxField>);

  await expect.element(box).toHaveAttribute("aria-invalid", "true");
  await expect.element(box).toHaveAttribute("aria-describedby", screen.getByText(errorText).element().id);
  await expect.element(box).toHaveAccessibleDescription(errorText);
  await expect.element(screen.getByText(errorText)).not.toHaveAttribute("role");
});

test("a description from outside stays, and the error line is read before it", async () => {
  const withError = (error: string | undefined) => (
    <>
      <CheckboxField error={error} aria-describedby="hint">
        {consentLabel}
      </CheckboxField>
      <p id="hint">New</p>
    </>
  );
  const screen = await render(withError(undefined));
  const box = screen.getByRole("checkbox", { name: accessibleName });
  await expect.element(box).toHaveAccessibleDescription("New");

  await screen.rerender(withError(errorText));

  await expect.element(box).toHaveAccessibleDescription(`${errorText} New`);
  await expect.element(box).toHaveAttribute("aria-describedby", `${screen.getByText(errorText).element().id} hint`);
});

test("with an errorAlertKey the error line is an alert, and a new key makes a new alert element", async () => {
  const withKey = (errorAlertKey: number) => (
    <CheckboxField error={errorText} errorAlertKey={errorAlertKey}>
      {consentLabel}
    </CheckboxField>
  );
  const screen = await render(withKey(1));
  const alert = screen.getByRole("alert");
  await expect.element(alert).toHaveTextContent(errorText);
  const first = alert.element();

  await screen.rerender(withKey(1));
  const afterTheSameKey = alert.element();
  await screen.rerender(withKey(2));

  await expect.poll(() => first.isConnected).toBe(false);
  await expect.element(alert).toHaveTextContent(errorText);
  await expect.element(screen.getByRole("checkbox", { name: accessibleName })).toHaveAccessibleDescription(errorText);
  expect(afterTheSameKey).toBe(first);
  expect(screen.getByRole("alert").elements()).toHaveLength(1);
});

test("native attributes and a passed ref reach the checkbox", async () => {
  const ref = createRef<HTMLInputElement>();
  const onChange = vi.fn();
  const screen = await render(
    <CheckboxField ref={ref} name="consent" required onChange={onChange}>
      {consentLabel}
    </CheckboxField>,
  );
  const box = screen.getByRole("checkbox", { name: accessibleName });

  await expect.element(box).toHaveAttribute("type", "checkbox");
  await expect.element(box).toHaveAttribute("name", "consent");
  await expect.element(box).toBeRequired();
  expect(ref.current).toBe(box.element());

  await userEvent.click(box);

  await expect.element(box).toBeChecked();
  expect(onChange).toHaveBeenCalledTimes(1);
});

test("the box is 16 px, filled with --blue when ticked, and the error line is red", async () => {
  const screen = await render(<CheckboxField error={errorText}>{consentLabel}</CheckboxField>);
  const box = screen.getByRole("checkbox", { name: accessibleName });

  await expect.element(box).toBeVisible();
  const boxStyle = getComputedStyle(box.element());

  expect([boxStyle.width, boxStyle.height, boxStyle.accentColor]).toEqual(["16px", "16px", "rgb(11, 98, 196)"]);
  expect(getComputedStyle(screen.getByText(errorText).element()).color).toBe("rgb(192, 48, 61)");
  expect(getComputedStyle(screen.getByText(accessibleName).element()).overflowWrap).toBe("anywhere");
});
