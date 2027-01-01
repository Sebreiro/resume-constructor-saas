import { expect, onTestFinished, test, vi } from "vitest";
import { page, userEvent } from "vitest/browser";
import { render } from "vitest-browser-react";
import type { SignInMethodsResponseDto } from "@/api";
import { I18nProvider, setLanguage } from "@/shared/i18n";
import type { FormMessageProps } from "@/shared/ui";
import { PasswordRow } from "./password-row";
import type { PasswordWayIn } from "./use-ways-in";

/**
 * The English texts the tests look for.
 */
const texts = {
  name: "Password",
  set: "Set",
  notSet: "Not set",
  remove: "Remove password",
  add: "Add a password",
  field: "New password",
  hint: "At least 12 characters.",
  show: "Show password",
  onlyWayIn: "The password is your only way to sign in. Connect Google first, and then you can remove it.",
  saved: "Your password is saved. You can now sign in with it. Your other devices are signed out.",
  lastWayIn: "This is your only way to sign in, so it cannot be removed. Add another way first.",
} as const;

const address = "grace@example.test";

const goodPassword = "a password of the row test";

const formWidthPx = 400;

const both: SignInMethodsResponseDto = { hasPassword: true, hasGoogle: true };

const passwordOnly: SignInMethodsResponseDto = { hasPassword: true, hasGoogle: false };

const googleOnly: SignInMethodsResponseDto = { hasPassword: false, hasGoogle: true };

/**
 * What a test shows the row with: the ways in, whether the section is busy, and the row's message.
 */
interface RowLook {
  readonly ways: SignInMethodsResponseDto;
  readonly isBusy?: boolean;
  readonly message?: FormMessageProps;
}

type AddOutcome = Awaited<ReturnType<PasswordWayIn["add"]>>;

/**
 * Renders the Password row alone, with stand-ins for what the section gives it.
 *
 * @param look - The first look of the row.
 * @param addOutcome - How the stand-in of the add-password change ends; accepted when absent.
 * @returns The group of the row, its parts, the stand-ins, and `show` to render another look in its place.
 */
const renderRow = async (look: RowLook, addOutcome: AddOutcome = { kind: "ok", data: undefined }) => {
  const add = vi.fn<PasswordWayIn["add"]>(() => Promise.resolve(addOutcome));
  const remove = vi.fn<PasswordWayIn["remove"]>();
  const clearMessage = vi.fn<PasswordWayIn["clearMessage"]>();
  const elementOf = ({ ways, isBusy = false, message = {} }: RowLook) => (
    <I18nProvider>
      <PasswordRow ways={ways} email={address} isBusy={isBusy} row={{ message, add, remove, clearMessage }} />
    </I18nProvider>
  );
  const screen = await render(elementOf(look));
  const group = screen.getByRole("group", { name: texts.name, exact: true });

  return {
    screen,
    group,
    add,
    remove,
    clearMessage,
    field: group.getByLabelText(texts.field, { exact: true }),
    addButton: group.getByRole("button", { name: texts.add }),
    removeButton: group.getByRole("button", { name: texts.remove }),
    show: (next: RowLook) => screen.rerender(elementOf(next)),
  };
};

/**
 * Measures the room under a part of the row, up to the part below it.
 *
 * @param upper - The part above.
 * @param lower - The part below.
 * @returns The distance from the bottom edge of the upper part to the top edge of the lower one, in pixels.
 */
const roomUnder = (upper: Element, lower: Element): number =>
  lower.getBoundingClientRect().top - upper.getBoundingClientRect().bottom;

const accountInputOf = (container: Element): HTMLInputElement | null =>
  container.querySelector<HTMLInputElement>("input[autocomplete='username']");

test("with a password and Google the row shows 'Set' and a 'Remove password' that works", async () => {
  const { group, removeButton, remove, field } = await renderRow({ ways: both });

  await expect.element(group.getByText(texts.set, { exact: true })).toBeVisible();
  await expect.element(removeButton).toHaveAttribute("aria-disabled", "false");
  await expect.element(removeButton).not.toHaveAttribute("aria-describedby");
  await expect.element(field).not.toBeInTheDocument();
  expect(group.getByText(texts.onlyWayIn).elements()).toHaveLength(0);

  await removeButton.click();

  expect(remove).toHaveBeenCalledTimes(1);
});

test("a password that is the only way in: the button is unavailable with its sentence and sends nothing", async () => {
  const { group, removeButton, remove } = await renderRow({ ways: passwordOnly });

  await expect.element(group.getByText(texts.set, { exact: true })).toBeVisible();
  await expect.element(group.getByText(texts.onlyWayIn, { exact: true })).toBeVisible();
  await expect.element(removeButton).toHaveAttribute("aria-disabled", "true");
  await expect.element(removeButton).not.toHaveAttribute("disabled");
  await expect.element(removeButton).toHaveAccessibleDescription(texts.onlyWayIn);

  await userEvent.tab();
  await expect.element(removeButton).toHaveFocus();
  await userEvent.keyboard("{Enter}");
  await userEvent.keyboard(" ");
  await removeButton.click({ force: true });

  expect(remove).not.toHaveBeenCalled();
});

test("with no password the row shows 'Not set' and the add-password form", async () => {
  const { group, field, addButton, removeButton } = await renderRow({ ways: googleOnly });

  await expect.element(group.getByText(texts.notSet, { exact: true })).toBeVisible();
  await expect.element(field).toHaveValue("");
  await expect.element(field).toHaveAttribute("type", "password");
  await expect.element(field).toHaveAttribute("autocomplete", "new-password");
  await expect.element(field).not.toHaveAttribute("maxlength");
  await expect.element(field).toHaveAccessibleDescription(texts.hint);
  await expect.element(group.getByRole("checkbox", { name: texts.show })).not.toBeChecked();
  await expect.element(addButton).toHaveAttribute("type", "submit");
  await expect.element(addButton).toHaveAttribute("aria-disabled", "false");
  await expect.element(removeButton).not.toBeInTheDocument();
  expect(group.getByRole("textbox").elements()).toEqual([field.element()]);
});

test("the form names the account for a password manager in an input nobody sees or reaches", async () => {
  const { screen, group, field, addButton } = await renderRow({ ways: googleOnly });
  const accountInput = accountInputOf(screen.container);
  const box = accountInput?.getBoundingClientRect();

  expect(accountInput?.form).toBe(field.element().closest("form"));
  expect(accountInput?.value).toBe(address);
  expect([accountInput?.type, accountInput?.readOnly, accountInput?.tabIndex]).toEqual(["text", true, -1]);
  expect(accountInput?.getAttribute("aria-hidden")).toBe("true");
  expect(Math.max(box?.width ?? formWidthPx, box?.height ?? formWidthPx)).toBeLessThanOrEqual(1);
  expect(getComputedStyle(accountInput ?? document.body).clipPath).not.toBe("none");
  expect(group.getByRole("textbox").elements()).toEqual([field.element()]);

  await userEvent.tab();
  await expect.element(field).toHaveFocus();
  await userEvent.tab();
  await expect.element(group.getByRole("checkbox", { name: texts.show })).toHaveFocus();
  await userEvent.tab();
  await expect.element(addButton).toHaveFocus();
});

test("Enter in the field and a press on the button both add the typed password, and nothing else", async () => {
  const { field, addButton, add, clearMessage } = await renderRow({ ways: googleOnly });

  await field.fill(goodPassword);
  await userEvent.keyboard("{Enter}");
  await addButton.click();

  expect(add.mock.calls).toEqual([[goodPassword], [goodPassword]]);
  expect(clearMessage).not.toHaveBeenCalled();
});

test.for([
  { name: "an empty", value: "", line: "Enter a password." },
  { name: "a too short", value: "eleven char", line: "The password needs 12 characters or more." },
  { name: "a too long", value: "x".repeat(129), line: "The password can have 128 characters at most." },
])("$name password shows its line, sends nothing and puts focus in the field", async ({ value, line }) => {
  const { group, field, addButton, add, clearMessage } = await renderRow({ ways: googleOnly });
  await field.fill(value);

  await addButton.click();

  await expect.element(group.getByText(line, { exact: true })).toBeVisible();
  await expect.element(field).toHaveFocus();
  await expect.element(field).toHaveAccessibleDescription(`${line} ${texts.hint}`);
  expect(add).not.toHaveBeenCalled();
  expect(clearMessage).toHaveBeenCalledTimes(1);
});

test("a password of 12 and one of 128 characters are sent, and typing removes the line of a failed check", async () => {
  const { group, field, addButton, add } = await renderRow({ ways: googleOnly });
  await addButton.click();
  await expect.element(group.getByText("Enter a password.", { exact: true })).toBeVisible();

  await field.fill("x".repeat(12));
  await expect.element(group.getByText("Enter a password.", { exact: true })).not.toBeInTheDocument();
  await addButton.click();
  await field.fill("y".repeat(128));
  await addButton.click();

  expect(add.mock.calls.map(([sent]) => sent.length)).toEqual([12, 128]);
});

test("while the section is busy the buttons of the row wait, a press sends nothing, the field is open", async () => {
  const { field, addButton, removeButton, add, remove, show } = await renderRow({ ways: googleOnly, isBusy: true });

  await expect.element(addButton).toHaveAttribute("aria-disabled", "true");
  await expect.element(addButton).not.toHaveAttribute("disabled");
  await field.fill(goodPassword);
  await userEvent.keyboard("{Enter}");
  await addButton.click({ force: true });
  await expect.element(field).toHaveValue(goodPassword);

  await show({ ways: both, isBusy: true });
  await removeButton.click({ force: true });

  await expect.element(removeButton).toHaveAttribute("aria-disabled", "true");
  await expect.element(removeButton).not.toHaveAttribute("disabled");
  expect([add.mock.calls, remove.mock.calls]).toEqual([[], []]);
});

test("a field error of the server shows on the field, with the server's number", async () => {
  const refused = { kind: "fieldErrors", errors: { newPassword: { code: "TooShort", limit: 16 } } } as const;
  const { group, field, addButton } = await renderRow({ ways: googleOnly }, refused);
  await field.fill(goodPassword);

  await addButton.click();

  await expect.element(group.getByText("The password needs 16 characters or more.", { exact: true })).toBeVisible();
  await expect.element(field).toHaveFocus();
  await expect.element(field).toHaveValue(goodPassword);
});

test("the result of a change is written into the status element that was there before the change", async () => {
  const { group, addButton, removeButton, show } = await renderRow({ ways: googleOnly });
  const statusBefore = group.getByRole("status").element();

  await show({ ways: both, message: { status: { tone: "success", text: texts.saved } } });

  await expect.element(group.getByRole("status")).toHaveTextContent(texts.saved);
  await expect.element(group.getByRole("status")).toHaveAttribute("data-tone", "success");
  await expect.element(removeButton).toBeVisible();
  await expect.element(addButton).not.toBeInTheDocument();
  expect(group.getByRole("status").element()).toBe(statusBefore);
  expect(statusBefore.compareDocumentPosition(removeButton.element())).toBe(Node.DOCUMENT_POSITION_PRECEDING);
});

test("a problem of the row is an alert inside the row, under the sentence of an unavailable button", async () => {
  const problem = { text: texts.lastWayIn, alertKey: 1 };
  const { group } = await renderRow({ ways: passwordOnly, message: { problem } });
  const alert = group.getByRole("alert");
  const sentence = group.getByText(texts.onlyWayIn, { exact: true });

  await expect.element(alert).toHaveTextContent(texts.lastWayIn);
  expect(group.getByRole("status").element().textContent).toBe("");
  expect(sentence.element().compareDocumentPosition(alert.element())).toBe(Node.DOCUMENT_POSITION_FOLLOWING);
});

test("the typed password stays after a failure and is gone once the form left", async () => {
  const { field, addButton, add, show } = await renderRow({ ways: googleOnly }, { kind: "failed" });
  await field.fill(goodPassword);

  await addButton.click();
  await expect.poll(() => add.mock.calls).toHaveLength(1);
  await expect.element(field).toHaveValue(goodPassword);
  await show({ ways: both });
  await expect.element(field).not.toBeInTheDocument();
  await show({ ways: googleOnly });

  await expect.element(field).toHaveValue("");
  expect(document.body.innerHTML).not.toContain(goodPassword);
});

test("the distances of the row: the state value 4 px under the name, the control 8 or 16 px under it", async () => {
  const { group, field, addButton, removeButton, show } = await renderRow({ ways: googleOnly });
  const name = group.getByText(texts.name, { exact: true }).element();
  const notSet = group.getByText(texts.notSet, { exact: true }).element();
  const form = field.element().closest("form") ?? document.body;

  expect(getComputedStyle(name).fontSize).toBe("13px");
  expect(roomUnder(name, notSet)).toBeCloseTo(4, 1);
  expect(roomUnder(notSet, form)).toBeCloseTo(16, 1);
  expect(roomUnder(addButton.element().previousElementSibling ?? form, addButton.element())).toBeCloseTo(24, 1);

  await show({ ways: passwordOnly, message: { status: { tone: "success", text: texts.saved } } });
  const sentence = group.getByText(texts.onlyWayIn, { exact: true }).element();

  expect(roomUnder(group.getByText(texts.set, { exact: true }).element(), removeButton.element())).toBeCloseTo(8, 1);
  expect(roomUnder(removeButton.element(), sentence)).toBeCloseTo(8, 1);
  expect(getComputedStyle(sentence).fontSize).toBe("13px");
  expect(roomUnder(sentence, group.getByRole("status").element())).toBeCloseTo(16, 1);
});

test("the form is at most 400 px wide, and each button keeps its label on one line", async () => {
  onTestFinished(() => page.viewport(414, 896));
  await page.viewport(1280, 900);
  const { field, addButton, removeButton, show } = await renderRow({ ways: googleOnly });
  const form = field.element().closest("form");

  expect(form?.getBoundingClientRect().width).toBe(formWidthPx);
  expect(getComputedStyle(addButton.element()).whiteSpace).toBe("nowrap");
  expect(addButton.element().getBoundingClientRect().width).toBeLessThan(formWidthPx);

  await show({ ways: passwordOnly });

  expect(getComputedStyle(removeButton.element()).whiteSpace).toBe("nowrap");
});

test("the row shows its texts in Spanish too", async () => {
  const { screen, show } = await renderRow({ ways: googleOnly });

  await setLanguage("es");
  const group = screen.getByRole("group", { name: "Contraseña", exact: true });

  await expect.element(group.getByText("No configurada", { exact: true })).toBeVisible();
  await expect.element(group.getByRole("button", { name: "Añadir una contraseña" })).toBeVisible();
  await expect.element(group.getByLabelText("Nueva contraseña", { exact: true })).toBeVisible();

  await show({ ways: passwordOnly });

  await expect.element(group.getByText("Configurada", { exact: true })).toBeVisible();
  await expect
    .element(group.getByRole("button", { name: "Quitar la contraseña" }))
    .toHaveAccessibleDescription(
      "La contraseña es tu única forma de iniciar sesión. Conecta Google primero y después podrás quitarla.",
    );
});
