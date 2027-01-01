import { expect, test, vi } from "vitest";
import { page } from "vitest/browser";
import { applyAccountMock } from "@/api";
import type { AccountMock } from "@/api";
import { openAppAt } from "./app-harness";
import { queryClient } from "./query-client";

const mockAddress = "ada@example.test";

const main = page.getByRole("main");

const googleRow = main.getByRole("group", { name: "Google", exact: true });

const titleOf = (name: string) => main.getByRole("heading", { level: 1, name, exact: true });

/**
 * A page the user leaves for the sign-in provider, and what happens on the server until the browser shows it again.
 */
interface LeftPage {
  /** The address of the page. */
  readonly address: string;

  /** The title of the page. */
  readonly title: string;

  /** What the server answers while the page opens. */
  readonly before: AccountMock;

  /** What the server answers from the trip on. */
  readonly after: AccountMock;
}

/**
 * Opens a page of the app, waits for every answer it asks for, and then changes what the server answers, as a trip
 * to the sign-in provider does while the browser keeps the page.
 *
 * @param left - The page, and what the server answers before and after.
 * @returns A promise that settles when the page is shown and the server has changed.
 */
const leavePage = async ({ address, title, before, after }: LeftPage): Promise<void> => {
  await applyAccountMock(before);
  await openAppAt(address);
  await expect.element(titleOf(title)).toBeVisible();
  await vi.waitUntil(() => queryClient.isFetching() === 0);
  await applyAccountMock(after);
};

const visitor = { session: "signed-out" } as const;

const user = { session: "signed-in" } as const;

const signInPage = { address: "/sign-in", title: "Sign in" } as const;

const accountPage = { address: "/account", title: "Your account" } as const;

/**
 * Says what the browser says when it shows a page: with `true` for a page it kept, as after "Back", and with
 * `false` for a page it loaded.
 *
 * @param persisted - Whether the browser kept the page.
 */
const showPage = (persisted: boolean): void => {
  window.dispatchEvent(new PageTransitionEvent("pageshow", { persisted }));
};

test("the kept sign-in page moves on a user who signed in in the meantime", async () => {
  await leavePage({ ...signInPage, before: visitor, after: user });

  showPage(true);

  await expect.element(titleOf(accountPage.title)).toBeVisible();
  await expect.element(page.getByRole("button", { name: "Sign out" })).toBeVisible();
});

test("the kept account page shows the Google account that was connected in the meantime", async () => {
  const before = { ...user, waysIn: "password-only" } as const;
  await leavePage({ ...accountPage, before, after: { ...user, waysIn: "both" } });
  await expect.element(googleRow.getByText("Not connected", { exact: true })).toBeVisible();

  showPage(true);

  await expect.element(googleRow.getByText("Connected", { exact: true })).toBeVisible();
});

test("the kept account page shows nothing of an account that signed out in the meantime", async () => {
  await leavePage({ ...accountPage, before: user, after: visitor });
  await expect.element(main.getByText(mockAddress, { exact: true })).toBeVisible();

  showPage(true);

  await expect.element(titleOf(signInPage.title)).toBeVisible();
  expect(page.getByText(mockAddress).elements()).toHaveLength(0);
});

test.for(["loading", "failed"] as const)(
  "the kept account page does not keep the address of its account while the session request is %s",
  async (session) => {
    await leavePage({ ...accountPage, before: user, after: { session } });
    await expect.element(main.getByText(mockAddress, { exact: true })).toBeVisible();

    showPage(true);

    await vi.waitFor(() => {
      expect(page.getByText(mockAddress).elements()).toHaveLength(0);
    });
  },
);

test("a page the browser loaded asks nothing again", async () => {
  await leavePage({ ...signInPage, before: visitor, after: user });

  showPage(false);

  expect(queryClient.isFetching()).toBe(0);
  await expect.element(titleOf(signInPage.title)).toBeVisible();
});
