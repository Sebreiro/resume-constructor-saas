import { expect, onTestFinished, test } from "vitest";
import { page, userEvent } from "vitest/browser";
import { applyAccountMock, applyLibraryMock, mockFilledLibrary, sentLibraryRequests } from "@/api";
import { setLanguage } from "@/shared/i18n";
import { renderScreen, waitForArrival } from "@/shared/testing";
import { LibraryScreen } from "./library-screen";

const form = page.getByRole("form");

const button = (name: string) => form.getByRole("button", { name, exact: true });

/**
 * Renders the library page and opens the form of the stored profile.
 *
 * @returns The router of the page.
 */
const renderForm = async () => {
  await applyAccountMock({ session: "signed-in" });
  await applyLibraryMock({ library: mockFilledLibrary });
  const rendered = await renderScreen(<LibraryScreen />, { path: "/library" });
  await page.getByRole("button", { name: "Edit Profile", exact: true }).click();
  await expect.element(form.getByLabelText("Full name", { exact: true })).toHaveFocus();

  return rendered;
};

test("changes the texts of an open form with the language and keeps what was typed", async () => {
  await renderForm();
  const name = form.getByRole("textbox").first();
  await name.fill("");
  await form.getByLabelText("Location (optional)", { exact: true }).fill("London");
  await button("Save").click();
  await expect.element(form.getByText("Enter your name.", { exact: true })).toBeVisible();

  await setLanguage("es");

  await expect.element(page.getByRole("form", { name: "Editar perfil", exact: true })).toBeVisible();
  await expect.element(form.getByText("Escribe tu nombre.", { exact: true })).toBeVisible();
  await expect.element(form.getByText("Enter your name.", { exact: true })).not.toBeInTheDocument();
  await expect.element(name).toHaveValue("");
  await expect.element(form.getByRole("textbox").nth(1)).toHaveValue("London");
});

test("stands on the spacing of a form and is at most 400 pixels wide", async () => {
  onTestFinished(() => page.viewport(414, 896));
  await page.viewport(960, 640);
  await renderForm();
  const boxOf = (element: Element | null | undefined) => element?.getBoundingClientRect() ?? new DOMRect();
  const title = boxOf(form.getByText("Edit profile", { exact: true }).element());
  const fields = [...form.element().querySelectorAll("label")].map(boxOf);
  const inputs = [...form.element().querySelectorAll("input")].map(boxOf);
  const [save, cancel] = [button("Save"), button("Cancel")].map((found) => boxOf(found.element()));

  const gaps = [
    (fields[0]?.top ?? 0) - title.bottom,
    (fields[1]?.top ?? 0) - (inputs[0]?.bottom ?? 0),
    (save?.top ?? 0) - (inputs[1]?.bottom ?? 0),
    (cancel?.left ?? 0) - (save?.right ?? 0),
  ];

  expect(gaps.map(Math.round)).toEqual([24, 16, 24, 16]);
  expect(boxOf(form.element()).width).toBe(400);
});

test("Escape does not cancel a form, and nothing is sent while the user types", async () => {
  await renderForm();

  await userEvent.type(form.getByLabelText("Full name", { exact: true }), " Lovelace");
  await userEvent.keyboard("{Escape}");
  await waitForArrival();

  await expect.element(form.getByLabelText("Full name", { exact: true })).toHaveValue("Ada Pérez Lovelace");
  expect(sentLibraryRequests()).toEqual([]);
});

test("scrolls the sentence of a held form into view", async () => {
  onTestFinished(() => page.viewport(414, 896));
  await page.viewport(414, 240);
  const { router } = await renderForm();
  await form.getByLabelText("Full name", { exact: true }).fill("Ada Lovelace");
  button("Save").element().scrollIntoView({ block: "end" });

  void router.navigate({ to: "/account" });

  await expect.element(form.getByRole("alert")).toBeInTheDocument();
  const bottom = () => form.getByRole("alert").element().getBoundingClientRect().bottom;
  await expect.poll(() => Math.floor(bottom())).toBeLessThanOrEqual(240);
});
