import { expect, onTestFinished, test } from "vitest";
import { page, userEvent } from "vitest/browser";
import {
  applyAccountMock,
  applyLibraryMock,
  libraryQueryOptions,
  libraryReads,
  mockEmptyLibrary,
  mockFilledLibrary,
  releaseHeldLibraryRequests,
  sentLibraryRequests,
  sessionQueryOptions,
} from "@/api";
import type { LibraryCallAnswer, LibraryMock } from "@/api";
import { expectRunningRequest, pressByKey, renderScreen, waitForArrival } from "@/shared/testing";
import { itemFormCases } from "./item-form-cases";
import { LibraryScreen } from "./library-screen";

const emptyText = "No name yet. Your name and your location stand at the top of every resume.";

const failedText = "The server failed to answer. Try again.";

const fullText =
  "There is no room for another item. A list can hold 200 items and the library 2,000. " +
  "Delete something you no longer need first.";

const { libraryId } = mockEmptyLibrary;

const anotherLibrary = {
  ...mockEmptyLibrary,
  libraryId: "01980000-0000-7000-8000-0000000000ff",
  profile: { version: 7, fullName: "Lin Chen", location: null },
};

const title = page.getByRole("heading", { level: 1, name: "Your library", exact: true });

const profile = page.getByRole("region", { name: "Profile", exact: true });

const addButton = page.getByRole("button", { name: "Add your profile", exact: true });

const editButton = page.getByRole("button", { name: "Edit Profile", exact: true });

const form = page.getByRole("form");

const nameField = page.getByLabelText("Full name", { exact: true });

const locationField = page.getByLabelText("Location (optional)", { exact: true });

const save = page.getByRole("button", { name: "Save", exact: true });

const cancel = page.getByRole("button", { name: "Cancel", exact: true });

/**
 * Renders the library page of a signed-in user.
 *
 * @param mock - The state of the library API; an empty library when absent.
 * @returns The query client, and the readers of the description list and of the announcement region.
 */
const renderLibrary = async (mock: LibraryMock = {}) => {
  await applyAccountMock({ session: "signed-in" });
  await applyLibraryMock(mock);
  const { screen, queryClient } = await renderScreen(<LibraryScreen />, { path: "/library" });
  await expect.element(profile).toBeVisible();

  return {
    queryClient,
    listNow: () => [...screen.container.querySelectorAll("dt, dd")].map(({ textContent }) => textContent),
    announced: () => screen.container.querySelector("[role='status']")?.textContent,
  };
};

/**
 * Opens the form of the stored profile and types another name and another location.
 *
 * @param answer - What the save answers.
 * @returns What {@link renderLibrary} returns.
 */
const renderTyped = async (answer: LibraryCallAnswer = "ok") => {
  const rendered = await renderLibrary({ library: mockFilledLibrary, calls: { saveProfile: answer } });
  await editButton.click();
  await nameField.fill("Ada Lovelace");
  await locationField.fill("London");

  return rendered;
};

const expectTyped = async (): Promise<void> => {
  await expect.element(nameField).toHaveValue("Ada Lovelace");
  await expect.element(locationField).toHaveValue("London");
};

const sentBodies = () => sentLibraryRequests().map(({ body }) => body);

/**
 * Saves the typed profile with an answer the mock holds, and waits until the save has been sent.
 *
 * @param answer - The held answer.
 * @returns What {@link renderLibrary} returns.
 */
const renderHeldSave = async (answer: LibraryCallAnswer) => {
  const rendered = await renderTyped(answer);
  await save.click();
  await expect.poll(() => sentBodies().length).toBe(1);

  return rendered;
};

itemFormCases({
  name: "an edit of the profile",
  page: <LibraryScreen />,
  operation: "saveProfile",
  library: mockFilledLibrary,
  open: () => editButton.click(),
  field: nameField,
  typed: "Ada Lovelace",
  kept: { operation: "saveProfile", version: 2, title: "Edit profile", edit: editButton },
  changed: {
    library: { ...mockFilledLibrary, profile: { version: 4, fullName: "Ada Byron", location: null } },
    savedText: "Ada Byron",
    version: 4,
    edit: editButton,
  },
});

itemFormCases({
  name: "the first profile",
  page: <LibraryScreen />,
  operation: "saveProfile",
  library: mockEmptyLibrary,
  open: () => addButton.click(),
  field: nameField,
  typed: "Ada Lovelace",
  kept: { operation: "saveProfile", version: 1, title: "Edit profile", edit: editButton },
  changed: { library: mockFilledLibrary, savedText: "Ada Pérez", version: 1, edit: editButton },
});

test("shows the empty text and the add button", async () => {
  const { listNow } = await renderLibrary();

  await expect.element(profile.getByText(emptyText, { exact: true })).toBeVisible();
  await expect.element(addButton).toBeVisible();

  expect(listNow()).toEqual([]);
  await expect.element(editButton).not.toBeInTheDocument();
});

test("opens the form in place of the button, with focus in its first field", async () => {
  await renderLibrary();
  const top = addButton.element().getBoundingClientRect().top;

  await addButton.click();

  await expect.element(page.getByRole("form", { name: "Add your profile", exact: true })).toBeVisible();
  await expect.element(nameField).toHaveFocus();
  await expect.element(addButton).not.toBeInTheDocument();
  await expect.element(nameField).toHaveValue("");
  await expect.element(nameField).toBeRequired();
  await expect.element(nameField).toHaveAttribute("autocomplete", "name");
  const card = form.element().closest("[class*='card']")?.getBoundingClientRect();
  expect(Math.round(card?.top ?? 0)).toBe(Math.round(top));
});

test("shows the saved profile and gives focus to Edit", async () => {
  const { listNow, announced } = await renderLibrary();
  await addButton.click();

  await nameField.fill("  Ada   Pérez ");
  await locationField.fill("Lisbon");
  await userEvent.keyboard("{Enter}");

  await expect.element(editButton).toHaveFocus();
  expect(listNow()).toEqual(["Full name", "Ada Pérez", "Location", "Lisbon"]);
  expect(announced()).toBe("Added.");
  await expect.element(form).not.toBeInTheDocument();
  await expect.element(page.getByText(emptyText, { exact: true })).not.toBeInTheDocument();
});

test("leaves out an empty location", async () => {
  const { listNow } = await renderLibrary({ library: mockFilledLibrary });
  await editButton.click();

  await locationField.fill("  ");
  await save.click();

  await expect.element(editButton).toHaveFocus();
  expect(listNow()).toEqual(["Full name", "Ada Pérez"]);
  expect(sentBodies()).toEqual([{ libraryId, fullName: "Ada Pérez", version: 1 }]);
});

test("sends no version the first time and the seen one later", async () => {
  const { announced } = await renderLibrary();
  await addButton.click();
  await nameField.fill("Ada Pérez");
  await save.click();
  await editButton.click();
  await expect.element(page.getByRole("form", { name: "Edit profile", exact: true })).toBeVisible();
  await expect.element(nameField).toHaveFocus();

  await nameField.fill("Ada Lovelace");
  await save.click();

  await expect.element(editButton).toHaveFocus();
  expect(sentBodies()).toEqual([
    { libraryId, fullName: "Ada Pérez" },
    { libraryId, fullName: "Ada Lovelace", version: 1 },
  ]);
  expect(announced()).toBe("Saved.");
});

test("closes an unchanged form without a request", async () => {
  await renderLibrary({ library: mockFilledLibrary });
  await editButton.click();

  await save.click();

  await expect.element(editButton).toHaveFocus();
  await expect.element(form).not.toBeInTheDocument();
  await waitForArrival();
  expect([sentBodies(), libraryReads()]).toEqual([[], 1]);
});

test("Save on the empty form of a new profile says what is missing and sends nothing", async () => {
  await renderLibrary();
  await addButton.click();

  await save.click();

  await expect.element(page.getByText("Enter your name.", { exact: true })).toBeVisible();
  await expect.element(nameField).toHaveFocus();
  await expect.element(nameField).toHaveAttribute("aria-invalid", "true");
  expect(sentBodies()).toEqual([]);
});

test("Cancel drops what was typed", async () => {
  const { listNow } = await renderTyped();

  await cancel.click();

  await expect.element(editButton).toHaveFocus();
  expect(listNow()).toEqual(["Full name", "Ada Pérez", "Location", "Lisbon"]);
  await editButton.click();
  await expect.element(nameField).toHaveValue("Ada Pérez");
  expect(sentBodies()).toEqual([]);
});

test("Cancel of a new profile gives focus back to the add button", async () => {
  await renderLibrary();
  await addButton.click();
  await nameField.fill("Ada");

  await cancel.click();

  await expect.element(addButton).toHaveFocus();
});

test.for([
  { answer: "NotFound", status: 404, traceId: "00-mock-trace-02" },
  { answer: "failed", status: 500, traceId: "00-mock-trace-01" },
] as const)(
  "keeps the typed text after any other refusal and shows a failed request with its trace id: $status",
  async ({ answer, traceId }) => {
    const { announced } = await renderTyped(answer);

    await pressByKey(save);

    await expect.element(form.getByRole("alert")).toHaveTextContent(failedText);
    await expect.element(form.getByText(`Trace ID: ${traceId}`, { exact: true })).toBeVisible();
    await expectTyped();
    await expect.element(save).toHaveFocus();
    await expect.element(save).toHaveAttribute("aria-disabled", "false");
    expect(announced()).toBe("");

    await applyLibraryMock({ calls: { saveProfile: "ok" } });
    await save.click();

    await expect.element(editButton).toHaveFocus();
    expect(sentBodies()[1]).toEqual({ libraryId, fullName: "Ada Lovelace", location: "London", version: 1 });
  },
);

test.for([
  { answer: "RateLimited", text: "Too many attempts. Wait a few minutes and try again." },
  { answer: "LibraryFull", text: fullText },
  { answer: "ListFull", text: fullText },
] as const)(
  "shows the text of a refusal that has one of its own, with no trace id: $answer",
  async ({ answer, text }) => {
    await renderTyped(answer);

    await pressByKey(save);

    await expect.element(form.getByRole("alert")).toHaveTextContent(text);
    await expect.element(form.getByText(/Trace ID/u)).not.toBeInTheDocument();
    await expectTyped();
    await expect.element(save).toHaveFocus();
    await applyLibraryMock({ calls: { saveProfile: "ok" } });
    await save.click();
    await expect.element(editButton).toHaveFocus();
  },
);

test("a field error for a field the form does not have is a failure with a trace id", async () => {
  await renderTyped([{ field: "company", code: "Required" }]);

  await save.click();

  await expect.element(form.getByRole("alert")).toHaveTextContent(failedText);
  await expect.element(form.getByText("Trace ID: 00-mock-trace-02", { exact: true })).toBeVisible();
  await expectTyped();
  await expect.element(save).toHaveAttribute("aria-disabled", "false");
});

test.for([{ late: "ItemChanged" }, { late: "offline" }] as const)(
  "keeps what was typed while the save ran when its answer $late arrives late",
  async (answer) => {
    await renderHeldSave(answer);

    await nameField.fill("Ada King");
    releaseHeldLibraryRequests();

    await expect.element(form.getByRole("alert")).toBeVisible();
    await expect.element(nameField).toHaveValue("Ada King");
    await expect.element(locationField).toHaveValue("London");
  },
);

test("keeps the typed text and the version of the form when the library is asked again", async () => {
  const { queryClient } = await renderTyped();
  await applyLibraryMock({
    library: { ...mockFilledLibrary, profile: { version: 5, fullName: "Ada Byron", location: null } },
  });

  await queryClient.refetchQueries({ queryKey: libraryQueryOptions().queryKey });

  expect(libraryReads()).toBe(2);
  await expectTyped();
  await save.click();
  await expect.poll(sentBodies).toEqual([{ libraryId, fullName: "Ada Lovelace", location: "London", version: 1 }]);
});

test("keeps the form of a new profile when the library that is asked again has one", async () => {
  const { queryClient } = await renderLibrary();
  await addButton.click();
  await nameField.fill("Ada Lovelace");
  await applyLibraryMock({ library: mockFilledLibrary });

  await queryClient.refetchQueries({ queryKey: libraryQueryOptions().queryKey });

  await expect.element(nameField).toHaveValue("Ada Lovelace");
  await expect.element(page.getByRole("form", { name: "Add your profile", exact: true })).toBeVisible();
  await save.click();
  await expect.poll(sentBodies).toEqual([{ libraryId, fullName: "Ada Lovelace" }]);
});

test("shows the field errors on Save only", async () => {
  await renderLibrary({
    library: mockFilledLibrary,
    calls: { saveProfile: [{ field: "location", code: "Invalid" }] },
  });
  await editButton.click();
  await nameField.fill("");
  await locationField.fill("x".repeat(201));
  await expect.element(nameField).not.toHaveAttribute("aria-invalid", "true");

  await save.click();

  await expect.element(page.getByText("Enter your name.", { exact: true })).toBeVisible();
  await expect.element(page.getByText("This can have 200 characters at most.", { exact: true })).toBeVisible();
  await expect.element(nameField).toHaveFocus();
  expect(sentBodies()).toEqual([]);
  await nameField.fill("Ada");
  await expect.element(page.getByText("Enter your name.", { exact: true })).not.toBeInTheDocument();
  await locationField.fill("Lisbon");
  await save.click();

  const refusedText = "This text holds a character that cannot be saved. Delete the text and type it again.";
  await expect.element(page.getByText(refusedText, { exact: true })).toBeVisible();
  await expect.element(locationField).toHaveFocus();
  await expect.element(nameField).toHaveValue("Ada");
});

test("says Saving while it runs, keeps the fields and lets every button wait", async () => {
  const { listNow } = await renderTyped("loading");

  await save.click();

  await expectRunningRequest({ block: form, button: save, text: "Saving…" });
  await expect.element(cancel).toHaveAttribute("aria-disabled", "true");
  await expect.element(nameField).not.toHaveAttribute("disabled");
  await expect.element(nameField).not.toHaveAttribute("readonly");
  await expect.poll(sentBodies).toHaveLength(1);
  await cancel.click({ force: true });
  await nameField.click();
  await userEvent.keyboard("{Enter}");
  await waitForArrival();
  expect(sentBodies()).toHaveLength(1);
  await expectTyped();

  await applyLibraryMock({ library: "loading" });
  releaseHeldLibraryRequests();
  await expect.poll(libraryReads).toBe(2);
  await expectRunningRequest({ block: form, button: save, text: "Saving…" });
  expect(listNow()).toEqual([]);
});

test.for(["$t(page.title)", "{{x}} {{name}}", "<b>Ada</b>"])(
  "shows the name %s as it was typed, and nothing of it is read as markup or as a placeholder",
  async (fullName) => {
    const { listNow } = await renderLibrary();
    await addButton.click();

    await nameField.fill(fullName);
    await save.click();

    await expect.element(editButton).toHaveFocus();
    expect(listNow()).toEqual(["Full name", fullName]);
    await editButton.click();
    await expect.element(nameField).toHaveValue(fullName);
  },
);

test("wraps a name without a space inside the card, and every text takes its own direction", async () => {
  onTestFinished(() => page.viewport(414, 896));
  await page.viewport(320, 640);
  await renderLibrary({
    library: {
      ...mockFilledLibrary,
      profile: { version: 1, fullName: "م".repeat(200), location: "W".repeat(200) },
    },
  });
  const values = [...profile.element().querySelectorAll("dd")];

  await expect.element(editButton).toBeVisible();

  expect(values.map((value) => getComputedStyle(value).direction)).toEqual(["rtl", "ltr"]);
  expect(values.every((value) => value.scrollWidth <= value.clientWidth)).toBe(true);
  expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(320);
});

test("puts the actions beside the text on a wide page and under it on a narrow one", async () => {
  onTestFinished(() => page.viewport(414, 896));
  const gapOf = () => {
    const list = profile.element().querySelector("dl");
    const label = list?.querySelector("dt")?.getBoundingClientRect() ?? new DOMRect();
    const button = editButton.element().getBoundingClientRect();
    const beside = (button.top + button.bottom - label.top - label.bottom) / 2;
    return { beside, under: button.top - (list?.getBoundingClientRect().bottom ?? 0) };
  };
  await page.viewport(960, 640);
  await renderLibrary({ library: mockFilledLibrary });
  await expect.element(editButton).toBeVisible();

  expect(Math.abs(gapOf().beside)).toBeLessThan(1);
  await page.viewport(959, 640);

  await expect.poll(() => Math.round(gapOf().under)).toBe(8);
});

test("a save that is answered with the library of another account drops everything of the first one", async () => {
  const { queryClient, listNow, announced } = await renderHeldSave("loading");
  await applyLibraryMock({ library: anotherLibrary });
  await applyAccountMock({ session: "loading" });

  releaseHeldLibraryRequests();

  await expect.element(page.getByText("Loading your library…", { exact: true })).toBeVisible();
  await expect.element(title).toHaveFocus();
  expect([listNow(), announced(), form.elements()]).toEqual([[], "", []]);
  expect(document.body.textContent).not.toContain("Ada");
  await expect.element(page.getByRole("alert")).not.toBeInTheDocument();
  await waitForArrival();
  expect(libraryReads()).toBe(2);

  queryClient.setQueryData(sessionQueryOptions().queryKey, {
    state: "SignedIn",
    email: "lin@example.test",
    language: "en",
  });
  await expect.poll(listNow).toEqual(["Full name", "Lin Chen"]);
  expect([announced(), libraryReads()]).toEqual(["", 3]);
});

test.for(["failed", "offline"] as const)(
  "reads the library again behind the form after a save that got no good answer: %s",
  async (answer) => {
    const { listNow } = await renderHeldSave({ late: answer });
    await applyLibraryMock({
      library: { ...mockFilledLibrary, profile: { version: 2, fullName: "Ada Lovelace", location: "London" } },
    });
    await nameField.fill("Ada King");

    releaseHeldLibraryRequests();

    await expect.poll(libraryReads).toBe(2);
    await waitForArrival();
    await expect.element(form.getByRole("alert")).toBeVisible();
    await expect.element(nameField).toHaveValue("Ada King");
    await expect.element(nameField).toHaveFocus();
    await cancel.click();
    await expect.poll(listNow).toEqual(["Full name", "Ada Lovelace", "Location", "London"]);
  },
);

test("keeps the form when neither the save nor the read after it gets an answer", async () => {
  await renderTyped("offline");
  await applyLibraryMock({ library: "NotFound" });

  await save.click();

  await expect.element(form.getByRole("alert")).toBeVisible();
  await expect.poll(libraryReads).toBe(2);
  await waitForArrival();
  await expectTyped();
  await expect.element(form.getByRole("alert")).toBeVisible();
});

test.for(["ItemChanged", "failed"] as const)(
  "drops everything when the library that is read after a save without success is the one of another account: %s",
  async (answer) => {
    const { listNow, announced } = await renderTyped(answer);
    await applyLibraryMock({ library: anotherLibrary });

    await save.click();

    await expect.poll(listNow).toEqual(["Full name", "Lin Chen"]);
    await expect.element(form).not.toBeInTheDocument();
    await expect.element(title).toHaveFocus();
    expect([announced(), document.body.textContent.includes("Ada")]).toEqual(["", false]);
  },
);

test("Cancel of a new profile gives focus to Edit when the library has one after a failed save", async () => {
  await renderLibrary({ calls: { saveProfile: "failed" } });
  await addButton.click();
  await nameField.fill("Ada Lovelace");
  await applyLibraryMock({ library: mockFilledLibrary });
  await save.click();
  await expect.element(page.getByText(failedText, { exact: true })).toBeVisible();
  await expect.poll(libraryReads).toBe(2);

  await cancel.click();

  await expect.element(editButton).toHaveFocus();
});
