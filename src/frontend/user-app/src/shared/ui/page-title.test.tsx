import { expect, test } from "vitest";
import { render } from "vitest-browser-react";
import { PageTitle } from "./page-title";

test("PageTitle renders a level-one heading", async () => {
  const screen = await render(<PageTitle>My resumes</PageTitle>);

  await expect.element(screen.getByRole("heading", { level: 1, name: "My resumes" })).toBeVisible();
});

test("PageTitle has the page-title style: 32 px, weight 700, line height 1.25, --bright", async () => {
  const screen = await render(<PageTitle>Settings</PageTitle>);
  const style = getComputedStyle(screen.getByRole("heading", { name: "Settings" }).element());

  expect(style.fontSize).toBe("32px");
  expect(style.fontWeight).toBe("700");
  expect(style.lineHeight).toBe("40px");
  expect(style.color).toBe("rgb(15, 20, 25)");
  expect(style.marginTop).toBe("0px");
});
