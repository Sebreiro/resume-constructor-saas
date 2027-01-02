import { createRef } from "react";
import { expect, test, vi } from "vitest";
import { page, userEvent } from "vitest/browser";
import { render } from "vitest-browser-react";
import { I18nProvider } from "@/shared/i18n";
import { WebLinkField } from "./web-link";

test("the field asks for an address, says what the app adds, and passes the rest on", async () => {
  const [ref, onTyped] = [createRef<HTMLInputElement>(), vi.fn<(typed: string) => void>()];
  const field = page.getByLabelText("Link address (optional)", { exact: true });
  await render(
    <WebLinkField
      ref={ref}
      label="Link address (optional)"
      error="Enter a web address, such as https://example.com."
      onChange={({ target }) => {
        onTyped(target.value);
      }}
    />,
    { wrapper: I18nProvider },
  );

  await expect
    .element(field)
    .toHaveAccessibleDescription(
      "Enter a web address, such as https://example.com. Without https:// at the start, the app adds it.",
    );
  for (const [name, value] of [
    ["inputmode", "url"],
    ["autocapitalize", "none"],
    ["spellcheck", "false"],
    ["autocomplete", "off"],
  ] as const) {
    await expect.element(field).toHaveAttribute(name, value);
  }
  await expect.element(field).not.toBeRequired();
  await expect.element(field).not.toHaveAttribute("maxlength");
  await userEvent.fill(field, "example.test");
  expect(onTyped).toHaveBeenLastCalledWith("example.test");
  expect(ref.current).toBe(field.element());
});
