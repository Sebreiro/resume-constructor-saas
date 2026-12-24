import { expect, test } from "vitest";
import { userEvent } from "vitest/browser";
import { render } from "vitest-browser-react";
import { Button } from "./button";
import { PrimaryButton } from "./primary-button";

/**
 * Reads the computed background color of the element a locator finds.
 *
 * @param element - The rendered element.
 * @returns The CSS `background-color` value, for example `rgb(11, 98, 196)`.
 */
const backgroundOf = (element: Element): string => getComputedStyle(element).backgroundColor;

test("Button passes native attributes through", async () => {
  const screen = await render(
    <Button type="submit" disabled title="Save the resume" aria-describedby="hint" className="extra" data-kind="save">
      Save
    </Button>,
  );
  const button = screen.getByRole("button", { name: "Save" });

  await expect.element(button).toHaveAttribute("type", "submit");
  await expect.element(button).toBeDisabled();
  await expect.element(button).toHaveAttribute("title", "Save the resume");
  await expect.element(button).toHaveAttribute("aria-describedby", "hint");
  await expect.element(button).toHaveAttribute("data-kind", "save");
  await expect.element(button).toHaveClass("extra");
});

test("Button is of type button when no type is passed", async () => {
  const screen = await render(<Button>Close</Button>);

  await expect.element(screen.getByRole("button", { name: "Close" })).toHaveAttribute("type", "button");
});

test("PrimaryButton renders Button with its fixed props", async () => {
  const screen = await render(
    <>
      <PrimaryButton size="compact">Primary</PrimaryButton>
      <Button variant="filled" size="compact">
        Base
      </Button>
    </>,
  );
  const primary = screen.getByRole("button", { name: "Primary" }).element();
  const base = screen.getByRole("button", { name: "Base" }).element();

  expect(primary.getAttribute("class")).toBe(base.getAttribute("class"));
  expect(primary.getAttribute("type")).toBe("button");
});

test("PrimaryButton has the filled look from the global stylesheet", async () => {
  const screen = await render(<PrimaryButton>Look up</PrimaryButton>);
  const primary = screen.getByRole("button", { name: "Look up" }).element();

  expect(backgroundOf(primary)).toBe("rgb(11, 98, 196)");
  expect(getComputedStyle(primary).color).toBe("rgb(255, 255, 255)");
});

test("Button keeps the look of its own variant", async () => {
  const screen = await render(
    <>
      <Button variant="tonal">Tonal</Button>
      <Button variant="outlined">Outlined</Button>
    </>,
  );

  expect(backgroundOf(screen.getByRole("button", { name: "Tonal" }).element())).toBe("rgb(211, 221, 236)");
  expect(backgroundOf(screen.getByRole("button", { name: "Outlined" }).element())).toBe("rgb(234, 237, 241)");
});

test("a button reached with the keyboard shows the global focus ring: 2 px --blue with a 2 px offset", async () => {
  const screen = await render(
    <>
      <PrimaryButton>Try again</PrimaryButton>
      <Button variant="outlined">Cancel</Button>
    </>,
  );

  for (const name of ["Try again", "Cancel"]) {
    await userEvent.tab();
    const button = screen.getByRole("button", { name });
    await expect.element(button).toHaveFocus();
    const style = getComputedStyle(button.element());

    expect(button.element().matches(":focus-visible")).toBe(true);
    expect([style.outlineStyle, style.outlineWidth, style.outlineColor, style.outlineOffset]).toEqual([
      "solid",
      "2px",
      "rgb(11, 98, 196)",
      "2px",
    ]);
  }
});
