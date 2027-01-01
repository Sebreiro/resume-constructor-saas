import { expect, test } from "vitest";
import { page, userEvent } from "vitest/browser";
import {
  applyAccountMock,
  applyLibraryMock,
  libraryReads,
  mockEmptyLibrary,
  mockFilledLibrary,
  releaseHeldLibraryRequests,
  sentLibraryRequests,
} from "@/api";
import type { LibraryCallAnswer } from "@/api";
import { renderScreen, waitForArrival } from "@/shared/testing";
import { LibraryScreen } from "./library-screen";

const changedText =
  "This was changed in another tab or on another device after you opened it. " +
  "Your text is not saved yet. Choose which one to keep.";

const failedText = "The server failed to answer. Try again.";

const { libraryId } = mockEmptyLibrary;

const button = (name: string) => page.getByRole("button", { name, exact: true });

const [save, cancel, useSaved, saveMine, edit, add] = [
  button("Save"),
  button("Cancel"),
  button("Use the saved text"),
  button("Save mine over it"),
  button("Edit Profile"),
  button("Add your profile"),
];

const form = page.getByRole("form");

const block = form.getByRole("group", { name: "Saved now", exact: true });

const message = form.getByRole("alert");

const nameField = page.getByLabelText("Full name", { exact: true });

const textsOf = (root: Element): string[] => [...root.querySelectorAll("dd")].map(({ textContent }) => textContent);

const savedNow = () => block.elements().flatMap(textsOf);

const lastBody = () => sentLibraryRequests().at(-1)?.body;

/**
 * Gives the library as another tab left it.
 *
 * @param version - The version of its profile.
 * @param fullName - The name in its profile.
 */
const storedAs = (version: number, fullName: string) => ({
  ...mockFilledLibrary,
  profile: { version, fullName, location: "Porto" },
});

/**
 * Renders the library page, opens the form of the profile and types another name.
 *
 * @param opening - The button that opens the form: of the stored profile, or of a first one.
 * @returns The router, and the readers of the announcement region and of the page outside the form.
 */
const renderTyped = async (opening = edit) => {
  await applyAccountMock({ session: "signed-in" });
  await applyLibraryMock({ library: opening === edit ? mockFilledLibrary : mockEmptyLibrary });
  const { screen, router } = await renderScreen(<LibraryScreen />, { path: "/library" });
  await opening.click();
  await nameField.fill("Ada Lovelace");

  return {
    router,
    announced: () => screen.container.querySelector("[role='status']")?.textContent,
    shownNow: () => textsOf(screen.container),
  };
};

/**
 * Saves the typed name after another tab saved "Ada Byron" as version 2, and waits for the choice.
 *
 * @param opening - The button that opens the form.
 * @returns What {@link renderTyped} returns.
 */
const renderConflict = async (opening = edit) => {
  const rendered = await renderTyped(opening);
  await applyLibraryMock({ library: storedAs(2, "Ada Byron"), calls: { saveProfile: "ItemChanged" } });
  await save.click();
  await expect.element(saveMine).toBeVisible();

  return rendered;
};

/**
 * Presses "Save mine over it" with the keyboard, so focus is on it while the answer comes.
 *
 * @param answer - What the save answers.
 */
const pressSaveMine = async (answer: LibraryCallAnswer): Promise<void> => {
  await applyLibraryMock({ calls: { saveProfile: answer } });
  saveMine.element().focus();
  await userEvent.keyboard("{Enter}");
};

const expectChoice = async (): Promise<void> => {
  await expect.element(save).toHaveAttribute("aria-disabled", "true");
  await expect.element(useSaved).toHaveAttribute("aria-disabled", "false");
  await expect.element(saveMine).toHaveAttribute("aria-disabled", "false");
};

test("keeps the typed text, shows the saved one and the two choices, and Save waits", async () => {
  const { announced } = await renderConflict();

  await expect.element(message).toHaveTextContent(changedText);
  await expect.element(nameField).toHaveValue("Ada Lovelace");
  expect(savedNow()).toEqual(["Ada Byron", "Porto"]);
  await expect.element(edit).not.toBeInTheDocument();
  await expectChoice();
  await expect.element(save).toHaveFocus();
  await expect.element(save).toHaveAccessibleDescription(changedText);
  await expect.element(cancel).toHaveAttribute("aria-disabled", "false");
  expect(announced()).toBe("");

  await userEvent.keyboard("{Enter}");
  await nameField.click();
  await userEvent.keyboard("{Enter}");
  await waitForArrival();
  expect(sentLibraryRequests()).toHaveLength(1);
});

test("puts 16 pixels between the message, the saved text and the two buttons", async () => {
  await renderConflict();
  const boxOf = (element: Element | null | undefined) => element?.getBoundingClientRect() ?? new DOMRect();
  const [blockBox, listBox] = [boxOf(block.element()), boxOf(block.element().querySelector("dl"))];

  const gaps = [
    blockBox.top - boxOf(message.element()).bottom,
    boxOf(useSaved.element()).top - listBox.bottom,
    boxOf(saveMine.element()).left - boxOf(useSaved.element()).right,
  ];

  expect(gaps.map(Math.round)).toEqual([16, 16, 16]);
});

test("says Saving until the saved text was read", async () => {
  await renderTyped();
  await applyLibraryMock({ library: { late: storedAs(2, "Ada Byron") }, calls: { saveProfile: "ItemChanged" } });

  await save.click();

  await expect.poll(libraryReads).toBe(2);
  await expect.element(form.getByRole("status")).toHaveTextContent("Saving…");
  await expect.element(message).not.toBeInTheDocument();
  await expect.element(cancel).toHaveAttribute("aria-disabled", "true");
  releaseHeldLibraryRequests();
  await expect.element(message).toHaveTextContent(changedText);
});

test("closes the form when the saved text says the same as the one typed last", async () => {
  const { announced, shownNow } = await renderTyped();
  await applyLibraryMock({ library: storedAs(2, "Ada King"), calls: { saveProfile: { late: "ItemChanged" } } });
  await save.click();
  await expect.poll(() => sentLibraryRequests().length).toBe(1);
  await nameField.fill("  Ada   King ");
  await page.getByLabelText("Location (optional)", { exact: true }).fill("Porto");

  releaseHeldLibraryRequests();

  await expect.element(edit).toHaveFocus();
  await expect.element(form).not.toBeInTheDocument();
  expect([announced(), shownNow()]).toEqual(["Saved.", ["Ada King", "Porto"]]);
});

test("a first profile that another tab made meanwhile is a choice too, and goes over the shown one", async () => {
  const { announced } = await renderConflict(add);
  await expect.element(page.getByRole("form", { name: "Add your profile", exact: true })).toBeVisible();
  expect(savedNow()).toEqual(["Ada Byron", "Porto"]);
  expect(lastBody()).toEqual({ libraryId, fullName: "Ada Lovelace" });

  await pressSaveMine("ok");

  await expect.element(edit).toHaveFocus();
  expect(lastBody()).toEqual({ libraryId, fullName: "Ada Lovelace", version: 2 });
  expect(announced()).toBe("Saved.");
});

test("Cancel of a first profile that another tab made gives focus to the Edit of that one", async () => {
  const { shownNow } = await renderConflict(add);

  await cancel.click();

  await expect.element(edit).toHaveFocus();
  expect(shownNow()).toEqual(["Ada Byron", "Porto"]);
});

test("Use the saved text closes the form, says so and gives focus to Edit", async () => {
  const { announced, shownNow } = await renderConflict();

  await useSaved.click();

  await expect.element(edit).toHaveFocus();
  await expect.element(form).not.toBeInTheDocument();
  expect([announced(), shownNow()]).toEqual(["The saved text is kept.", ["Ada Byron", "Porto"]]);
  expect(sentLibraryRequests()).toHaveLength(1);
});

test("a press elsewhere says the choice again and gives focus to Cancel", async () => {
  const { router } = await renderConflict();
  const first = message.element();

  void router.navigate({ to: "/account" });

  await expect.element(cancel).toHaveFocus();
  await expect.poll(() => message.element() === first).toBe(false);
  await expect.element(message).toHaveTextContent(changedText);
  await expect.element(nameField).toHaveValue("Ada Lovelace");
  await expectChoice();
});

test("Save mine over it, while it runs: says Saving, lets both buttons wait and moves none", async () => {
  await renderConflict();
  const topBefore = saveMine.element().getBoundingClientRect().top;

  await pressSaveMine("loading");

  await expect.element(form.getByRole("status")).toHaveTextContent("Saving…");
  await expect.element(message).not.toBeInTheDocument();
  await expect.element(saveMine).toHaveFocus();
  await expect.element(saveMine).toHaveAttribute("aria-disabled", "true");
  await expect.element(useSaved).toHaveAttribute("aria-disabled", "true");
  expect(saveMine.element().getBoundingClientRect().top).toBe(topBefore);
  await userEvent.keyboard("{Enter}");
  await useSaved.click({ force: true });
  await waitForArrival();
  expect(sentLibraryRequests()).toHaveLength(2);
  await expect.element(form).toBeVisible();
});

test("Save mine over it, saved: sends the version that was shown and closes the form", async () => {
  const { announced, shownNow } = await renderConflict();
  await nameField.fill("Ada King");

  await pressSaveMine("ok");

  await expect.element(edit).toHaveFocus();
  expect(lastBody()).toEqual({ libraryId, fullName: "Ada King", location: "Lisbon", version: 2 });
  expect([announced(), shownNow()]).toEqual(["Saved.", ["Ada King", "Lisbon"]]);
});

test("Save mine over it, a check fails: sends nothing, keeps the message and shows the line", async () => {
  await renderConflict();
  await nameField.fill(" ");

  await pressSaveMine("ok");

  await expect.element(nameField).toHaveFocus();
  await expect.element(nameField).toHaveAccessibleDescription("Enter your name.");
  await expect.element(message).toHaveTextContent(changedText);
  await expectChoice();
  expect(sentLibraryRequests()).toHaveLength(1);
});

test("Save mine over it, a field error: shows the line and the message again", async () => {
  await renderConflict();

  await pressSaveMine([{ field: "fullName", code: "Invalid" }]);

  await expect.element(nameField).toHaveFocus();
  await expect.element(nameField).toHaveAttribute("aria-invalid", "true");
  await expect.element(message).toHaveTextContent(changedText);
  expect(savedNow()).toEqual(["Ada Byron", "Porto"]);
  await expectChoice();
});

test("Save mine over it, changed again: shows the newer text and never goes over one that was not shown", async () => {
  await renderConflict();
  const first = message.element();
  await applyLibraryMock({ library: storedAs(3, "Ada King") });

  await pressSaveMine("ItemChanged");

  await expect.poll(savedNow).toEqual(["Ada King", "Porto"]);
  await expect.element(message).toHaveTextContent(changedText);
  await expect.poll(() => message.element() === first).toBe(false);
  await expect.element(saveMine).toHaveFocus();
  await expect.element(nameField).toHaveValue("Ada Lovelace");
  expect(lastBody()).toMatchObject({ fullName: "Ada Lovelace", version: 2 });
  await expectChoice();

  await pressSaveMine("ok");
  await expect.element(edit).toHaveFocus();
  expect(lastBody()).toMatchObject({ fullName: "Ada Lovelace", version: 3 });
});

test("Save mine over it, changed again to the same text: closes the form", async () => {
  const { announced } = await renderConflict();
  await applyLibraryMock({
    library: { ...mockFilledLibrary, profile: { version: 3, fullName: "Ada Lovelace", location: "Lisbon" } },
  });

  await pressSaveMine("ItemChanged");

  await expect.element(edit).toHaveFocus();
  expect(announced()).toBe("Saved.");
});

test("Save mine over it, a failed request: keeps the shown text, and the retry goes over that one only", async () => {
  await renderConflict();
  await applyLibraryMock({ library: storedAs(3, "Ada King") });

  await pressSaveMine("failed");

  await expect.element(message).toHaveTextContent(failedText);
  await expect.element(form.getByText("Trace ID: 00-mock-trace-01", { exact: true })).toBeVisible();
  await expect.poll(libraryReads).toBe(3);
  await waitForArrival();
  expect(savedNow()).toEqual(["Ada Byron", "Porto"]);
  await expect.element(saveMine).toHaveFocus();
  await expect.element(nameField).toHaveValue("Ada Lovelace");
  await expectChoice();

  await pressSaveMine("ok");
  await expect.element(edit).toHaveFocus();
  expect(lastBody()).toMatchObject({ fullName: "Ada Lovelace", version: 2 });
});

test("Save mine over it, a failed read: keeps the last text that was read and its version", async () => {
  await renderConflict();
  await applyLibraryMock({ library: "failed" });

  await pressSaveMine("ItemChanged");

  await expect.element(message).toHaveTextContent(failedText);
  await expect.element(form.getByText("Trace ID: 00-mock-trace-01", { exact: true })).toBeVisible();
  expect(savedNow()).toEqual(["Ada Byron", "Porto"]);
  await expect.element(saveMine).toHaveFocus();
  await expectChoice();

  await pressSaveMine("ok");
  await expect.poll(lastBody).toMatchObject({ fullName: "Ada Lovelace", version: 2 });
});

test("a saved text that cannot be read after the first refusal is a failure, and Save tries again", async () => {
  await renderTyped();
  await applyLibraryMock({ library: "failed", calls: { saveProfile: "ItemChanged" } });

  await save.click();

  await expect.element(message).toHaveTextContent(failedText);
  await expect.element(save).toHaveAttribute("aria-disabled", "false");
  await expect.element(block).not.toBeInTheDocument();
  await applyLibraryMock({ library: storedAs(2, "Ada Byron") });
  await save.click();

  await expect.poll(savedNow).toEqual(["Ada Byron", "Porto"]);
  expect(lastBody()).toMatchObject({ fullName: "Ada Lovelace", version: 1 });
});
