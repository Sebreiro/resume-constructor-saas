import { expect, test } from "vitest";
import { page, userEvent } from "vitest/browser";
import {
  applyAccountMock,
  applyLibraryMock,
  libraryReads,
  mockFilledLibrary,
  releaseHeldLibraryRequests,
  sentLibraryRequests,
} from "@/api";
import type { ContactResponseDto, LibraryCallAnswer, LibraryResponseDto } from "@/api";
import { mockedRequestKindCases, pressByKey, waitForArrival } from "@/shared/testing";
import { isInSight, makeTallPage, putAtLowerEdge } from "./item-form-cases";
import { LibraryScreen } from "./library-screen";
import {
  button,
  languageRows,
  phoneWidth,
  renderWithLibrary,
  resizePage,
  rightmostIn,
  showLanguage,
  testContact,
  testEmail,
  testPhone,
} from "./library-test-page";
import { wholeQuestion } from "./section-cases";

const email: ContactResponseDto = { ...testEmail, version: 4 };

const withContacts = (...contacts: readonly ContactResponseDto[]): LibraryResponseDto => ({
  ...mockFilledLibrary,
  contacts: [...contacts],
});

const questionText = wholeQuestion("Delete this contact? You cannot undo this.");

const changedText = "This was changed in another tab or on another device. Read it again above before you delete it.";

const question = page.getByRole("group", { name: questionText, exact: true });

const [deleteEmail, confirm, keep] = [
  button("Delete E-mail ada@example.test"),
  button("Delete the contact"),
  button("Keep it"),
];

const heading = page.getByRole("heading", { name: "Contacts", exact: true });

const contacts = page.getByRole("region", { name: "Contacts", exact: true });

const alert = question.getByRole("alert");

/**
 * Renders the library page with an e-mail address and a testPhone number, and opens the question on the first.
 *
 * @param answer - What a deletion answers.
 * @returns The query client, and the readers of the values of the list and of the announcement region.
 */
const openQuestion = async (answer: LibraryCallAnswer = "ok") => {
  const { screen, queryClient } = await renderWithLibrary(<LibraryScreen />, {
    library: withContacts(email, testPhone),
    calls: { deleteContact: answer },
  });
  await expect.element(page.getByText(email.value, { exact: true })).toBeVisible();
  expect(deleteEmail.elements()).toHaveLength(1);
  await deleteEmail.click();
  await expect.element(question).toBeVisible();

  return {
    queryClient,
    valuesNow: () =>
      contacts
        .getByRole("listitem")
        .elements()
        .map((item) => item.querySelector("p + p[dir]")?.textContent),
    announced: () => screen.container.querySelector("[role='status']")?.textContent,
  };
};

test("opens under the item, takes focus and is a group named by the question", async () => {
  await openQuestion();

  await expect.element(question).toHaveFocus();
  const top = question.element().getBoundingClientRect().top;
  expect(Math.round(top - deleteEmail.element().getBoundingClientRect().bottom)).toBe(16);
  await expect.element(page.getByText(email.value, { exact: true })).toBeVisible();
  await expect.element(alert).not.toBeInTheDocument();
  await userEvent.tab();
  await expect.element(confirm).toHaveFocus();
  await userEvent.tab();
  await expect.element(keep).toHaveFocus();
});

const contactQuestions = {
  en: { open: /^Delete Phone/u, text: questionText },
  es: {
    open: /^Eliminar Teléfono/u,
    text: wholeQuestion("¿Eliminar este contacto? No podrás deshacerlo.", "es"),
  },
} as const;

test.for(languageRows)(
  "says in one paragraph that the contact also leaves the resumes, and nothing runs out of 320 pixels: $language",
  async (row) => {
    await resizePage(phoneWidth);
    await renderWithLibrary(<LibraryScreen />, { library: withContacts(testContact(1, "W".repeat(200))) });
    await expect.element(page.getByRole("button", { name: contactQuestions.en.open })).toBeVisible();
    await showLanguage(row);
    const { open, text } = contactQuestions[row.language];

    await page.getByRole("button", { name: open }).click();

    const asked = page.getByRole("group", { name: text, exact: true });
    await expect.element(asked).toHaveFocus();
    expect(asked.element().querySelector("p")?.textContent).toBe(text);
    const card = asked.element().closest("ul")?.getBoundingClientRect();
    expect(rightmostIn(asked.element())).toBeLessThanOrEqual((card?.right ?? 0) - 16);
    expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(phoneWidth);
  },
);

test("does nothing on a second Enter or a double press", async () => {
  await openQuestion();
  await keep.click();
  (deleteEmail.element() as HTMLElement).focus();

  await userEvent.keyboard("{Enter}{Enter}");
  await expect.element(question).toHaveFocus();
  await keep.click();
  await deleteEmail.dblClick();

  await expect.element(question).toHaveFocus();
  await waitForArrival();
  expect(sentLibraryRequests()).toEqual([]);
});

test("Keep it gives focus back to Delete", async () => {
  const { valuesNow } = await openQuestion();

  await keep.click();

  await expect.element(deleteEmail).toHaveFocus();
  await expect.element(question).not.toBeInTheDocument();
  expect(valuesNow()).toEqual([email.value, testPhone.value]);
});

test("a second press on Delete puts focus on the question", async () => {
  await openQuestion();
  await userEvent.tab();
  await expect.element(confirm).toHaveFocus();

  await deleteEmail.click();

  await expect.element(question).toHaveFocus();
});

test("another button closes the question and does what it says", async () => {
  await openQuestion();

  await button("Delete Phone +351 900 000 000").click();
  await expect.element(question).toHaveFocus();
  expect(question.elements()).toHaveLength(1);
  await button("Add a contact").click();

  await expect.element(page.getByLabelText("Kind", { exact: true })).toHaveFocus();
  await expect.element(question).not.toBeInTheDocument();
});

test("brings the text of a failed deletion into the window, with the red button", async () => {
  await makeTallPage(300);
  await openQuestion("failed");
  await userEvent.tab();
  await expect.element(confirm).toHaveFocus();
  putAtLowerEdge(confirm);

  await userEvent.keyboard("{Enter}");

  await expect.element(alert).toBeVisible();
  await expect.poll(() => [alert, confirm].map(isInSight)).toEqual([true, true]);
  await expect.element(confirm).toHaveFocus();
});

test("deletes, announces it and gives focus to the heading", async () => {
  const { valuesNow, announced } = await openQuestion("loading");

  await confirm.click();

  await expect.element(question.getByRole("status")).toHaveTextContent("Deleting…");
  await expect.element(question).toHaveAttribute("aria-busy", "true");
  for (const waiting of [confirm, keep, deleteEmail, button("Add a contact")]) {
    await expect.element(waiting).toHaveAttribute("aria-disabled", "true");
  }
  await keep.click({ force: true });
  await expect.element(question).toBeVisible();
  await confirm.click({ force: true });
  await expect.poll(sentLibraryRequests).toHaveLength(1);
  releaseHeldLibraryRequests();

  await expect.element(heading).toHaveFocus();
  await expect.poll(announced).toBe("Deleted.");
  expect(valuesNow()).toEqual([testPhone.value]);
  expect(sentLibraryRequests()).toEqual([{ operation: "deleteContact", id: email.id, version: 4 }]);
  await expect.element(button("Add a contact")).toHaveAttribute("aria-disabled", "false");
});

test("shows the empty text after the last contact was deleted", async () => {
  const { queryClient, announced } = await openQuestion();
  await applyLibraryMock({ library: withContacts(email) });
  await queryClient.refetchQueries();

  await confirm.click();

  await expect.element(page.getByText(/^No contacts yet\./u)).toBeVisible();
  await expect.element(heading).toHaveFocus();
  await expect.poll(announced).toBe("Deleted.");
  expect(contacts.getByRole("list").elements()).toEqual([]);
});

test("shows a changed item again and asks once more with its new version", async () => {
  const { valuesNow, announced } = await openQuestion("ItemChanged");
  await applyLibraryMock({ library: withContacts({ ...email, version: 7, value: "grace@example.test" }, testPhone) });

  await pressByKey(confirm);

  await expect.element(alert).toHaveTextContent(changedText);
  expect(valuesNow()).toEqual(["grace@example.test", testPhone.value]);
  await expect.element(confirm).toHaveFocus();
  await expect.element(confirm).toHaveAttribute("aria-disabled", "false");
  await applyLibraryMock({ calls: { deleteContact: "ok" } });
  await confirm.click();

  await expect.poll(announced).toBe("Deleted.");
  expect(sentLibraryRequests().map(({ version }) => version)).toEqual([4, 7]);
});

test.for(["NotFound", "ItemChanged"] as const)(
  "takes a gone item (%s) as deleted when the library is the same",
  async (answer) => {
    const { valuesNow, announced } = await openQuestion(answer);
    await applyLibraryMock({ library: withContacts(testPhone) });

    await confirm.click();

    await expect.element(heading).toHaveFocus();
    await expect.poll(announced).toBe("Deleted.");
    expect(valuesNow()).toEqual([testPhone.value]);
  },
);

test.for(["NotFound", "ok"] as const)(
  "says nothing about a deletion (%s) when the library is another one",
  async (answer) => {
    const { valuesNow, announced } = await openQuestion(answer);
    await applyAccountMock({ session: "signed-in-as-another" });
    await applyLibraryMock({ library: "empty" });

    await confirm.click();

    await expect.element(page.getByText(/^No contacts yet\./u)).toBeVisible();
    await expect.element(page.getByRole("heading", { level: 1 })).toHaveFocus();
    expect(valuesNow()).toEqual([]);
    await waitForArrival();
    expect(announced()).toBe("");
  },
);

test("a refused deletion whose read fails keeps the question with that failure", async () => {
  const { valuesNow } = await openQuestion("NotFound");
  await applyLibraryMock({ library: "failed" });

  await pressByKey(confirm);

  await expect.element(alert).toHaveTextContent("The server failed to answer. Try again.");
  expect(valuesNow()).toEqual([email.value, testPhone.value]);
  await expect.element(confirm).toHaveFocus();
});

test.for([
  ...mockedRequestKindCases.map(({ answer, text, traceId }) => ({ answer, text, traceId })),
  {
    answer: "RateLimited",
    text: "Too many attempts. Wait a few minutes and try again.",
    traceId: undefined,
  } as const,
])("keeps the question for a deletion that ends with $answer, and the red button tries again", async (row) => {
  const { announced, valuesNow } = await openQuestion(row.answer);

  await pressByKey(confirm);

  await expect.element(alert).toHaveTextContent(row.text);
  expect(question.getByText(/^Trace ID: /u).elements()).toHaveLength(row.traceId === undefined ? 0 : 1);
  await expect.element(confirm).toHaveFocus();
  expect(valuesNow()).toEqual([email.value, testPhone.value]);
  await applyLibraryMock({ calls: { deleteContact: "ok" } });
  await confirm.click();

  await expect.poll(announced).toBe("Deleted.");
  await expect.element(heading).toHaveFocus();
});

test("a deletion without an answer that was stored all the same ends as a good one", async () => {
  const { announced } = await openQuestion("failed");
  await applyLibraryMock({ library: withContacts(testPhone) });

  await confirm.click();

  await expect.poll(announced).toBe("Deleted.");
  await expect.element(heading).toHaveFocus();
  await expect.element(question).not.toBeInTheDocument();
});

test("says that the change is saved when the library cannot be read after a good deletion", async () => {
  await openQuestion();
  await applyLibraryMock({ library: "failed" });

  await confirm.click();

  await expect
    .element(page.getByRole("alert"))
    .toHaveTextContent("Your change is saved, but your library could not be loaded again. Try again.");
  await expect.element(page.getByRole("heading", { level: 1 })).toHaveFocus();
});

test.for([
  { focus: "in the question", isIn: true },
  { focus: "on something else", isIn: false },
])("closes the question of a contact that another read removed: focus was $focus", async ({ isIn }) => {
  const { queryClient, valuesNow, announced } = await openQuestion();
  const addProfile = button("Edit Profile");
  if (!isIn) {
    (addProfile.element() as HTMLElement).focus();
  }
  await applyLibraryMock({ library: withContacts(testPhone) });

  await queryClient.refetchQueries();

  await expect.element(question).not.toBeInTheDocument();
  await expect.element(isIn ? heading : addProfile).toHaveFocus();
  expect(valuesNow()).toEqual([testPhone.value]);
  expect(announced()).toBe("");
  await expect.element(button("Edit Phone +351 900 000 000")).toBeVisible();
});

test("closes the question of a contact that the read after a move removed", async () => {
  await openQuestion();
  await keep.click();
  await applyLibraryMock({ calls: { orderContacts: "loading" } });
  await button("Move down E-mail ada@example.test").click();
  await expect.poll(sentLibraryRequests).toHaveLength(1);
  await deleteEmail.click();
  await expect.element(question).toHaveFocus();
  const before = libraryReads();
  await applyLibraryMock({ library: withContacts(testPhone) });

  releaseHeldLibraryRequests();

  await expect.element(question).not.toBeInTheDocument();
  await expect.element(heading).toHaveFocus();
  expect(libraryReads()).toBe(before + 1);
});
