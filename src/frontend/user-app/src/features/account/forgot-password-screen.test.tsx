import { expect, test } from "vitest";
import { page, userEvent } from "vitest/browser";
import { applyAccountMock, sentAccountRequests } from "@/api";
import { ForgotPasswordScreen } from "./forgot-password-screen";
import { requestTests } from "./screen-cases";
import { renderScreen } from "./screen-harness";

const address = "grace@example.test";

const pageTitle = "Forgot your password?";

const inboxTitle = "Check your inbox";

const sentence = "Enter the e-mail address of your account, and we will send you a link to set a new password.";

const resetTextOf = (email: string): string =>
  `If ${email} has an account, we sent it a link to set a new password. ` +
  "The link works once and for a limited time.";

const resetSent =
  "Done. If the address has an account, a new e-mail is on its way. E-mails are sent at most once a minute.";

/**
 * The request the page sends for {@link address}, as the mock worker records it.
 */
const linkRequest = { operation: "forgotPassword", body: { email: address } } as const;

/**
 * Renders the forgot-password page.
 *
 * @returns The page, the router, the field, the button, the two message locators, and a locator of a title.
 */
const openPage = async () => {
  const { screen, router } = await renderScreen(<ForgotPasswordScreen />, { path: "/forgot-password" });

  return {
    screen,
    router,
    field: screen.getByRole("textbox"),
    sendLink: screen.getByRole("button", { name: "Send the link", exact: true }),
    message: screen.getByRole("status"),
    problem: screen.getByRole("alert"),
    titleOf: (name: string) => screen.getByRole("heading", { level: 1, name, exact: true }),
    press: (name: string) => screen.getByRole("button", { name, exact: true }).click(),
  };
};

/**
 * Renders the page, types an address and presses the button. It does not wait for the answer.
 *
 * @param typed - The address to type; {@link address} when absent.
 * @returns What {@link openPage} returns.
 */
const askForLink = async (typed: string = address) => {
  const opened = await openPage();

  await opened.field.fill(typed);
  await opened.sendLink.click();

  return opened;
};

test("first paint: the title, the sentence, one empty field, the button, the link back, focus not moved", async () => {
  const { screen, field, sendLink, message, problem, titleOf } = await openPage();
  const back = screen.getByRole("link", { name: "Back to sign in", exact: true });

  await expect.element(titleOf(pageTitle)).toBeVisible();
  await expect.element(screen.getByText(sentence, { exact: true })).toBeVisible();
  await expect.element(field).toHaveAccessibleName("E-mail address");
  await expect.element(field).toHaveValue("");
  await expect.element(field).toHaveAttribute("autocomplete", "email");
  await expect.element(sendLink).toHaveAttribute("type", "submit");
  await expect.element(back).toHaveAttribute("href", "/sign-in");
  await expect.element(back).not.toHaveAttribute("target");
  expect(screen.container.querySelectorAll("input")).toHaveLength(1);
  expect(screen.container.querySelectorAll("h1")).toHaveLength(1);
  expect(message.element().textContent).toBe("");
  expect(problem.elements()).toHaveLength(0);
  expect(document.activeElement).toBe(document.body);
  expect(sentAccountRequests()).toEqual([]);
});

test("Enter in the empty field sends nothing, keeps focus and shows the error line as an alert", async () => {
  const { field, problem } = await openPage();

  await field.click();
  await userEvent.keyboard("{Enter}");

  await expect.element(problem).toHaveTextContent("Enter your e-mail address.");
  await expect.element(field).toHaveFocus();
  await expect.element(field).toHaveAttribute("aria-invalid", "true");
  expect(sentAccountRequests()).toEqual([]);
});

test("a good address sends one forgotPassword request with the address without blanks around it", async () => {
  const { titleOf } = await askForLink(`  ${address} `);

  await expect.element(titleOf(inboxTitle)).toBeVisible();
  expect(sentAccountRequests()).toEqual([linkRequest]);
});

requestTests({
  operation: "forgotPassword",
  start: async () => {
    const { screen, field, sendLink } = await askForLink();

    return {
      block: page.elementLocator(screen.container.querySelector("form") ?? screen.container),
      button: sendLink,
      submitAgain: () => field.click().then(() => userEvent.keyboard("{Enter}")),
    };
  },
});

test.for([address, "nobody-has-this-address@example.test"])(
  "success for %s shows the inbox view with the reset text and the address, and the title has focus",
  async (email) => {
    const { screen, problem, titleOf } = await askForLink(email);

    await expect.element(titleOf(inboxTitle)).toHaveFocus();
    await expect.element(screen.getByText(resetTextOf(email), { exact: true })).toBeVisible();
    expect(screen.container.querySelectorAll("h1")).toHaveLength(1);
    expect(screen.container.querySelectorAll("form, input")).toHaveLength(0);
    expect(screen.getByRole("button").elements()).toHaveLength(2);
    expect(problem.elements()).toHaveLength(0);
    expect(sentAccountRequests()).toEqual([{ ...linkRequest, body: { email } }]);
  },
);

test("'Send the e-mail again' of the inbox view sends the same request again and shows its sent text", async () => {
  const { message, press } = await askForLink();

  await press("Send the e-mail again");

  await expect.poll(() => message.element().textContent).toBe(resetSent);
  expect(sentAccountRequests()).toEqual([linkRequest, linkRequest]);
});

test("'Use another address' brings the form back with the address kept, and the form sends again", async () => {
  const { field, sendLink, message, titleOf, press } = await askForLink();

  await press("Use another address");

  await expect.element(titleOf(pageTitle)).toHaveFocus();
  await expect.element(field).toHaveValue(address);
  expect(message.element().textContent).toBe("");
  expect(sentAccountRequests()).toEqual([linkRequest]);

  await sendLink.click();

  await expect.element(titleOf(inboxTitle)).toHaveFocus();
  expect(sentAccountRequests()).toEqual([linkRequest, linkRequest]);
});

test("'too many attempts' shows its text in the form message, with no trace id line", async () => {
  await applyAccountMock({ calls: { forgotPassword: "RateLimited" } });
  const { screen, field, problem, titleOf } = await askForLink();

  await expect.element(problem).toHaveTextContent("Too many attempts. Wait a few minutes and try again.");
  await expect.element(titleOf(pageTitle)).toBeVisible();
  await expect.element(field).toHaveValue(address);
  await expect.element(field).not.toHaveAttribute("aria-invalid");
  expect(problem.elements()).toHaveLength(1);
  expect(screen.container.textContent).not.toContain("Trace ID");
  expect(screen.container.textContent).not.toContain("00-mock-trace-02");
});
