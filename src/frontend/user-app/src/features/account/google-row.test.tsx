import { expect, test, vi } from "vitest";
import { userEvent } from "vitest/browser";
import { render } from "vitest-browser-react";
import { LeaveForProviderContext } from "@/api";
import type { LeaveForProvider } from "@/api";
import { I18nProvider, setLanguage } from "@/shared/i18n";
import type { FormMessageProps } from "@/shared/ui";
import { GoogleRow } from "./google-row";
import type { GoogleWayIn } from "./use-ways-in";

/**
 * The English texts the tests look for.
 */
const texts = {
  connected: "Connected",
  notConnected: "Not connected",
  connect: "Connect Google",
  disconnect: "Disconnect Google",
  googleOnly: "Google is your only way to sign in. Add a password first, and then you can disconnect it.",
  disconnected: "Google is disconnected. From now on, sign in with your password. Your other devices are signed out.",
  inUse:
    "This Google account is already connected to another Resume Constructor account. Disconnect it there first, or " +
    "choose another Google account.",
} as const;

/**
 * What a test shows the row with: the two ways in, whether the section is busy, and the row's message.
 */
interface RowCase {
  readonly hasPassword: boolean;
  readonly hasGoogle: boolean;
  readonly isBusy?: boolean;
  readonly message?: FormMessageProps;
}

const passwordAlone: RowCase = { hasPassword: true, hasGoogle: false };

const googleAlone: RowCase = { hasPassword: false, hasGoogle: true };

const bothWays: RowCase = { hasPassword: true, hasGoogle: true };

/**
 * Shows the Google row alone, with stand-ins for its two actions and for the move to the provider.
 *
 * @param first - What the row is shown with first.
 * @returns The group of the row, its one button, the stand-ins, and `showAgain` to show the row with other values.
 */
const showRow = async (first: RowCase) => {
  const leave = vi.fn<LeaveForProvider>();
  const actions = { connect: vi.fn<GoogleWayIn["connect"]>(), disconnect: vi.fn<GoogleWayIn["disconnect"]>() };
  const rowOf = ({ isBusy = false, message = {}, ...ways }: RowCase) => (
    <I18nProvider>
      <LeaveForProviderContext value={leave}>
        <GoogleRow ways={ways} isBusy={isBusy} row={{ message, ...actions }} />
      </LeaveForProviderContext>
    </I18nProvider>
  );
  const shown = await render(rowOf(first));
  const group = shown.getByRole("group", { name: "Google", exact: true });

  return {
    group,
    leave,
    ...actions,
    button: group.getByRole("button"),
    showAgain: (next: RowCase) => shown.rerender(rowOf(next)),
  };
};

const topGap = (above: Element, below: Element): number =>
  below.getBoundingClientRect().top - above.getBoundingClientRect().bottom;

test.for([
  { name: "a password alone", ways: passwordAlone, state: texts.notConnected, label: texts.connect, waits: "false" },
  { name: "Google alone", ways: googleAlone, state: texts.connected, label: texts.disconnect, waits: "true" },
  { name: "both ways in", ways: bothWays, state: texts.connected, label: texts.disconnect, waits: "false" },
])("with $name the row shows its state and one tonal button that keeps its label on one line", async (look) => {
  const { group, button } = await showRow(look.ways);

  await expect.element(group.getByText(look.state, { exact: true })).toBeVisible();
  await expect.element(button).toHaveTextContent(look.label);
  await expect.element(button).toHaveAttribute("type", "button");
  await expect.element(button).toHaveAttribute("aria-disabled", look.waits);
  await expect.element(button).not.toHaveAttribute("disabled");
  expect(getComputedStyle(button.element()).whiteSpace).toBe("nowrap");
  expect(topGap(group.getByText(look.state, { exact: true }).element(), button.element())).toBeCloseTo(8, 1);
  expect(group.getByRole("status").element().textContent).toBe("");
  expect(group.getByRole("alert").elements()).toHaveLength(0);
});

test("a press on 'Connect Google' starts the trip once, with the function that leaves for the provider", async () => {
  const { button, connect, disconnect, leave } = await showRow(passwordAlone);

  await button.click();

  expect(connect.mock.calls).toEqual([[leave]]);
  expect(disconnect).not.toHaveBeenCalled();
  expect(leave).not.toHaveBeenCalled();
});

test("one press on 'Disconnect Google' disconnects, with no confirmation", async () => {
  const { group, button, connect, disconnect } = await showRow(bothWays);

  await expect.element(button).not.toHaveAttribute("aria-describedby");
  await button.click();

  expect(disconnect).toHaveBeenCalledTimes(1);
  expect(connect).not.toHaveBeenCalled();
  expect(group.getByRole("button").elements()).toHaveLength(1);
  expect(document.querySelector("dialog, [role='dialog'], [role='alertdialog']")).toBeNull();
});

test("Google as the only way in: the button is a tab stop with its sentence, and no key or press sends", async () => {
  const { group, button, connect, disconnect } = await showRow(googleAlone);
  const sentence = group.getByText(texts.googleOnly, { exact: true });

  await expect.element(sentence).toBeVisible();
  await expect.element(button).toHaveAccessibleDescription(texts.googleOnly);
  await userEvent.tab();
  await expect.element(button).toHaveFocus();
  await userEvent.keyboard("{Enter}");
  await userEvent.keyboard(" ");
  await button.click({ force: true });

  expect([connect.mock.calls, disconnect.mock.calls]).toEqual([[], []]);
  expect(topGap(button.element(), sentence.element())).toBeCloseTo(8, 1);
  expect(getComputedStyle(sentence.element()).fontSize).toBe("13px");
});

test.for([
  { name: "'Connect Google'", ways: passwordAlone },
  { name: "'Disconnect Google'", ways: bothWays },
])("while the section is busy $name waits, stays a tab stop and a press starts nothing", async ({ ways }) => {
  const { button, connect, disconnect } = await showRow({ ...ways, isBusy: true });

  await expect.element(button).toHaveAttribute("aria-disabled", "true");
  await expect.element(button).not.toHaveAttribute("disabled");
  await expect.element(button).not.toHaveAttribute("aria-describedby");
  await userEvent.tab();
  await userEvent.keyboard("{Enter}");
  await button.click({ force: true });

  await expect.element(button).toHaveFocus();
  expect([connect.mock.calls, disconnect.mock.calls]).toEqual([[], []]);
});

test("a result is written into the status element that was there before the control changed", async () => {
  const { group, button, showAgain } = await showRow(bothWays);
  const statusBefore = group.getByRole("status").element();
  const buttonBefore = button.element();

  await showAgain({ ...passwordAlone, message: { status: { tone: "success", text: texts.disconnected } } });

  await expect.element(group.getByRole("status")).toHaveTextContent(texts.disconnected);
  await expect.element(group.getByRole("status")).toHaveAttribute("data-tone", "success");
  await expect.element(button).toHaveTextContent(texts.connect);
  expect(group.getByRole("status").element()).toBe(statusBefore);
  expect(topGap(buttonBefore.isConnected ? buttonBefore : button.element(), statusBefore)).toBeGreaterThanOrEqual(16);
});

test("a problem of the row is an alert inside the row, under the sentence of an unavailable button", async () => {
  const { group } = await showRow({ ...googleAlone, message: { problem: { text: texts.inUse, alertKey: 4 } } });
  const alert = group.getByRole("alert");
  const sentence = group.getByText(texts.googleOnly, { exact: true }).element();

  await expect.element(alert).toHaveTextContent(texts.inUse);
  expect(group.getByRole("status").element().textContent).toBe("");
  expect(sentence.compareDocumentPosition(alert.element()) & Node.DOCUMENT_POSITION_FOLLOWING).not.toBe(0);
  expect(topGap(sentence, alert.element())).toBeGreaterThanOrEqual(16);
});

test("the row shows its texts in Spanish too", async () => {
  const { group, button, showAgain } = await showRow(passwordAlone);

  await setLanguage("es");

  await expect.element(group.getByText("No conectado", { exact: true })).toBeVisible();
  await expect.element(button).toHaveTextContent("Conectar Google");

  await showAgain(googleAlone);

  await expect.element(group.getByText("Conectado", { exact: true })).toBeVisible();
  await expect.element(button).toHaveTextContent("Desconectar Google");
  await expect.element(button).toHaveAccessibleDescription(/Google es tu única forma de iniciar sesión/u);
});
