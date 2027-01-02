import { expect, test } from "vitest";
import { userEvent } from "vitest/browser";
import { render } from "vitest-browser-react";
import { focusPageTitle, PageTitle } from "./page-title";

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

test("a title of 200 characters with no space breaks inside its box", async () => {
  const name = "a".repeat(200);
  const screen = await render(
    <div style={{ width: "400px" }}>
      <PageTitle>{name}</PageTitle>
    </div>,
  );
  const title = screen.getByRole("heading", { level: 1, name }).element();

  expect(title.clientWidth).toBe(400);
  expect(title.scrollWidth).toBe(400);
  expect(title.clientHeight).toBeGreaterThan(40);
});

test("the box of a title is as wide as its text, and a long title takes the lines it needs", async () => {
  const screen = await render(
    <div style={{ width: "272px" }}>
      <PageTitle>Library</PageTitle>
      <PageTitle>Your e-mail address is confirmed</PageTitle>
    </div>,
  );
  const boxOf = (name: string) => {
    const title = screen.getByRole("heading", { level: 1, name }).element();
    const text = document.createRange();
    text.selectNodeContents(title);
    return { box: title.getBoundingClientRect(), text: text.getBoundingClientRect() };
  };

  const short = boxOf("Library");
  expect(short.box.width).toBeCloseTo(short.text.width, 0);
  expect(short.box.left).toBe(short.text.left);
  const long = boxOf("Your e-mail address is confirmed");
  expect(long.box.width).toBeLessThanOrEqual(272);
  expect(long.box.height).toBeGreaterThan(40);
});

test("the title is not a tab stop", async () => {
  const screen = await render(
    <>
      <button type="button">Before</button>
      <PageTitle>Create your account</PageTitle>
      <button type="button">After</button>
    </>,
  );

  await expect.element(screen.getByRole("heading", { name: "Create your account" })).toHaveAttribute("tabindex", "-1");

  await userEvent.tab();
  await expect.element(screen.getByRole("button", { name: "Before" })).toHaveFocus();
  await userEvent.tab();
  await expect.element(screen.getByRole("button", { name: "After" })).toHaveFocus();
});

test("focusPageTitle moves focus to the title on the page", async () => {
  const screen = await render(
    <>
      <button type="button">Send</button>
      <PageTitle>Check your inbox</PageTitle>
    </>,
  );

  await userEvent.tab();
  await expect.element(screen.getByRole("button", { name: "Send" })).toHaveFocus();

  expect(focusPageTitle()).toBe(true);
  await expect.element(screen.getByRole("heading", { name: "Check your inbox" })).toHaveFocus();
});

test("focusPageTitle answers false when no title is on the page", async () => {
  expect(focusPageTitle()).toBe(false);

  const screen = await render(<PageTitle>Sign in</PageTitle>);

  await expect.element(screen.getByRole("heading", { name: "Sign in" })).toBeVisible();
  expect(focusPageTitle()).toBe(true);

  await screen.unmount();

  expect(focusPageTitle()).toBe(false);
  expect(document.activeElement).toBe(document.body);
});

/**
 * Builds a view with one title per name, each keyed by its name, so a title whose name stays is the same component
 * and a title with a new name is a new one.
 *
 * @param names - The texts of the titles, in their order on the page.
 * @returns The titles.
 */
const titlesOf = (names: readonly string[]) => (
  <>
    {names.map((name) => (
      <PageTitle key={name}>{name}</PageTitle>
    ))}
  </>
);

test("a new title takes the slot of the one before it", async () => {
  const screen = await render(titlesOf(["Create your account"]));

  await expect.element(screen.getByRole("heading", { name: "Create your account" })).toBeVisible();

  await screen.rerender(titlesOf(["Check your inbox"]));

  expect(focusPageTitle()).toBe(true);
  await expect.element(screen.getByRole("heading", { name: "Check your inbox" })).toHaveFocus();

  await screen.rerender(titlesOf(["Check your inbox", "Your e-mail address is confirmed"]));
  await screen.rerender(titlesOf(["Your e-mail address is confirmed"]));

  expect(focusPageTitle()).toBe(true);
  await expect.element(screen.getByRole("heading", { name: "Your e-mail address is confirmed" })).toHaveFocus();
});
