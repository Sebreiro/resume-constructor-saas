import { expect, onTestFinished, test, vi } from "vitest";
import { page } from "vitest/browser";
import { applyAccountMock } from "@/api";
import type { AccountMock } from "@/api";
import { openAppAt } from "./app-harness";

const termsTitle = "Terms of Service";

const main = page.getByRole("main");

const tryAgain = main.getByRole("button", { name: "Try again" });

/**
 * A press whose answer moves focus to the title of its page, when the page is still shown.
 */
interface PressCase {
  /** The page and the press, for the title of the test. */
  readonly name: string;

  /** The address of the page. */
  readonly address: string;

  /** What the server answers while the page opens. */
  readonly before: AccountMock;

  /** What the server answers to the press. */
  readonly after: AccountMock;

  /** The path of the request the press sends. */
  readonly route: string;

  /** Presses the button, once the page shows it. */
  readonly press: () => Promise<void>;
}

/**
 * Ticks the consent box of the consent page and presses "Create account".
 *
 * @returns A promise that settles after the press.
 */
const acceptDocuments = async (): Promise<void> => {
  await main.getByRole("checkbox", { name: /I accept the Terms of Service/u }).click();
  await main.getByRole("button", { name: "Create account" }).click();
};

const cases: readonly PressCase[] = [
  {
    name: "'Try again' on the account page",
    address: "/account",
    before: { session: "failed" },
    after: { session: "signed-in" },
    route: "/api/account/session",
    press: () => tryAgain.click(),
  },
  {
    name: "'Try again' on the consent page",
    address: "/sign-up/google",
    before: { pendingSignUp: "offline" },
    after: { pendingSignUp: "pending" },
    route: "/api/account/google/pending-sign-up",
    press: () => tryAgain.click(),
  },
  {
    name: "a sign-up the server no longer holds",
    address: "/sign-up/google",
    before: { pendingSignUp: "pending" },
    after: { calls: { googleSignUp: "GoogleSignUpExpired" } },
    route: "/api/account/google/sign-up",
    press: acceptDocuments,
  },
  {
    name: "'Try again' on the verification page",
    address: "/verify-email#id=0f8fad5b-d9cb-469f-a165-70867728950e&token=a-link-token",
    before: { calls: { verifyEmail: "offline" } },
    after: { calls: { verifyEmail: "ok" } },
    route: "/api/account/verify-email",
    press: () => tryAgain.click(),
  },
];

/**
 * Holds every answer of one path from now on, until the test lets it through.
 *
 * @param route - The path.
 * @returns The count of the answers that are held, and the function that lets them through.
 */
const holdAnswersOf = (route: string) => {
  const send = window.fetch.bind(window);
  const held: (() => void)[] = [];
  const spy = vi.spyOn(window, "fetch").mockImplementation(async (input, init) => {
    const answer = await send(input, init);
    if (input instanceof Request && new URL(input.url).pathname === route) {
      await new Promise<void>((letThrough) => {
        held.push(letThrough);
      });
    }
    return answer;
  });
  onTestFinished(() => {
    spy.mockRestore();
  });

  return {
    heldCount: () => held.length,
    letThrough: () => {
      held.forEach((letOne) => {
        letOne();
      });
    },
  };
};

test.for(cases)("the late answer to $name moves no focus on the page the user went to", async (row) => {
  await applyAccountMock(row.before);
  await openAppAt(row.address);
  await expect.element(main.getByRole("button").first()).toBeVisible();
  await applyAccountMock(row.after);
  const { heldCount, letThrough } = holdAnswersOf(row.route);
  await row.press();
  await expect.poll(heldCount).toBe(1);
  await page.getByRole("contentinfo").getByRole("link", { name: termsTitle, exact: true }).click();
  await expect.element(main.getByRole("heading", { level: 1, name: termsTitle, exact: true })).toHaveFocus();
  const product = page.getByRole("banner").getByRole("link").first();
  product.element().focus();

  letThrough();
  await new Promise((resolve) => {
    setTimeout(resolve, 150);
  });

  await expect.element(product).toHaveFocus();
});
