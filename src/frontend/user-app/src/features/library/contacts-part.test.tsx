import { expect, onTestFinished, test } from "vitest";
import { page, userEvent } from "vitest/browser";
import type { Locator } from "vitest/browser";
import {
  applyAccountMock,
  applyLibraryMock,
  libraryReads,
  mockCreatedAt,
  mockEmptyLibrary,
  mockFilledLibrary,
  releaseHeldLibraryRequests,
  sentLibraryRequests,
} from "@/api";
import type { ContactResponseDto, LibraryCallAnswer, LibraryMock, LibraryResponseDto } from "@/api";
import { setLanguage } from "@/shared/i18n";
import { waitForArrival } from "@/shared/testing";
import { changedSinceText, isInSight, itemFormCases, makeTallPage, putAtLowerEdge } from "./item-form-cases";
import { LibraryScreen } from "./library-screen";
import { button, languageRows, listChangedText, renderWithLibrary, testEmail, testPhone } from "./library-test-page";

const emptyText = "No contacts yet. Add an e-mail address, a phone number or a link.";

const goneText =
  "This is no longer in your library, so your text cannot be saved. Copy what you still need, then press Cancel.";

const contacts = page.getByRole("region", { name: "Contacts", exact: true });

const [addButton, save, cancel] = [button("Add a contact"), button("Save"), button("Cancel")];

const editEmail = button("Edit E-mail ada@example.test");

const editTyped = page.getByRole("button", { name: /^Edit E-mail grace/u });

const contactsHeading = page.getByRole("heading", { name: "Contacts", exact: true });

const form = page.getByRole("form");

const field = (label: string) => page.getByLabelText(label, { exact: true });

const [kindField, emailField, linkField, labelField] = [
  field("Kind"),
  field("E-mail address"),
  field("Link address"),
  field("Label"),
];

const withContacts = (list: readonly ContactResponseDto[]): LibraryResponseDto => ({
  ...mockFilledLibrary,
  contacts: [...list],
});

/**
 * Renders the library page of a signed-in user.
 *
 * @param mock - The state of the library API; an empty library when absent.
 * @returns The query client and the readers of the list, of its links and of the announcement region.
 */
const renderContacts = async (mock: LibraryMock = {}) => {
  const { screen, queryClient } = await renderWithLibrary(<LibraryScreen />, mock);
  await expect.element(page.getByRole("heading", { level: 3 }).first()).toBeVisible();
  const items = (): HTMLElement[] => [...screen.container.querySelectorAll<HTMLElement>("li:not([role='group'] li)")];

  return {
    queryClient,
    items,
    listNow: () => items().map((item) => [...item.querySelectorAll("p[dir]")].map(({ textContent }) => textContent)),
    linksNow: () =>
      [...screen.container.querySelectorAll("li:not([role='group'] li) a")].map((link) => link.getAttribute("href")),
    announced: () => screen.container.querySelector("[role='status']")?.textContent,
  };
};

const sentBodies = () => sentLibraryRequests().map(({ body }) => body);

itemFormCases({
  name: "an edit of a contact",
  page: <LibraryScreen />,
  operation: "editContact",
  library: mockFilledLibrary,
  open: () => editEmail.click(),
  field: emailField,
  typed: "grace@example.test",
  kept: {
    operation: "editContact",
    version: 2,
    title: "Edit contact",
    edit: editTyped,
    gone: { library: withContacts(mockFilledLibrary.contacts.slice(1)), focus: contactsHeading },
  },
  changed: {
    library: withContacts([
      {
        id: testEmail.id,
        version: 6,
        createdAt: mockCreatedAt,
        type: "Email",
        value: "byron@example.test",
        label: null,
      },
      ...mockFilledLibrary.contacts.slice(1),
    ]),
    savedText: "byron@example.test",
    version: 6,
    edit: page.getByRole("button", { name: /^Edit E-mail /u }),
  },
  gone: {
    what: "item",
    library: withContacts(mockFilledLibrary.contacts.slice(1)),
    focus: contactsHeading,
  },
});

itemFormCases({
  name: "a new contact",
  page: <LibraryScreen />,
  operation: "addContact",
  library: mockFilledLibrary,
  open: () => addButton.click(),
  field: emailField,
  typed: "grace@example.test",
  kept: {
    operation: "editContact",
    version: 1,
    title: "Edit contact",
    edit: editTyped,
    gone: { library: mockFilledLibrary, focus: contactsHeading },
  },
});

test("shows the empty text and the add button", async () => {
  const { items } = await renderContacts();

  await expect.element(contacts.getByText(emptyText, { exact: true })).toBeVisible();
  await expect.element(contacts.getByRole("button", { name: "Add a contact", exact: true })).toBeVisible();

  expect(items()).toEqual([]);
});

test("shows kind, value and the actions in the order of the user, with links in a new tab", async () => {
  const { listNow, linksNow } = await renderContacts({ library: mockFilledLibrary });

  await expect.element(editEmail).toBeVisible();

  expect(listNow()).toEqual([
    ["E-mail", "ada@example.test"],
    ["Talks", "https://ada.example.test/talks"],
  ]);
  expect(linksNow()).toEqual(["https://ada.example.test/talks"]);
  const link = page.getByRole("link", { name: "https://ada.example.test/talks", exact: true });
  await expect.element(link).toHaveAttribute("target", "_blank");
  await expect.element(link).toHaveAttribute("rel", "noopener noreferrer");
  await expect.element(contacts.getByText(emptyText, { exact: true })).not.toBeInTheDocument();
  await expect.element(contacts.getByRole("list")).toBeVisible();
});

test("a stored address that is no web address, and a label without a text, are shown as plain text", async () => {
  const stored = ["javascript:alert(1)", "data:text/html,x"].map((value, index): ContactResponseDto => {
    return {
      id: `01980000-0000-7000-8000-00000000001${String(index)}`,
      version: 1,
      createdAt: mockCreatedAt,
      type: "Other",
      value,
    };
  });
  const { listNow, linksNow } = await renderContacts({ library: withContacts(stored) });

  await expect.poll(listNow).toEqual([
    ["Other", "javascript:alert(1)"],
    ["Other", "data:text/html,x"],
  ]);

  expect(linksNow()).toEqual([]);
});

test("adds each kind at the end and gives focus back to the add button", async () => {
  const { listNow, linksNow, announced } = await renderContacts();
  const kinds = [
    { kind: "E-mail", name: "E-mail address", value: "ada@example.test" },
    { kind: "Phone", name: "Phone number", value: "+351 900 000 000" },
    { kind: "LinkedIn", name: "Link address", value: "https://linkedin.example.test/in/ada" },
    { kind: "GitHub", name: "Link address", value: "https://github.example.test/ada" },
    { kind: "Website", name: "Link address", value: "https://ada.example.test" },
  ];

  for (const { kind, name, value } of kinds) {
    await addButton.click();
    await expect.element(kindField).toHaveFocus();
    await kindField.selectOptions(kind);
    await field(name).fill(value);
    await userEvent.keyboard("{Enter}");
    await expect.element(addButton).toHaveFocus();
    expect(announced()).toBe("Added.");
  }

  expect(listNow()).toEqual(kinds.map(({ kind, value }) => [kind, value]));
  expect(linksNow()).toEqual(kinds.slice(2).map(({ value }) => value));
  expect(sentBodies()[0]).toEqual({ libraryId: mockEmptyLibrary.libraryId, type: "Email", value: "ada@example.test" });
});

test("opens the form of a new contact in place of the button, in a card of its own", async () => {
  await renderContacts({ library: mockFilledLibrary });
  const top = addButton.element().getBoundingClientRect().top;

  await addButton.click();

  await expect.element(page.getByRole("form", { name: "New contact", exact: true })).toBeVisible();
  await expect.element(addButton).not.toBeInTheDocument();
  expect(Math.round(form.element().closest("[class*='card']")?.getBoundingClientRect().top ?? 0)).toBe(Math.round(top));
  await cancel.click();
  await expect.element(addButton).toHaveFocus();
});

test("Save on the empty form of a new contact says what is missing and sends nothing", async () => {
  await renderContacts();
  await addButton.click();

  await save.click();

  await expect.element(page.getByText("Enter an e-mail address.", { exact: true })).toBeVisible();
  await expect.element(emailField).toHaveFocus();
  await kindField.selectOptions("Other");
  await expect.element(page.getByText("Enter an e-mail address.", { exact: true })).not.toBeInTheDocument();
  await save.click();
  await expect.element(page.getByText("Enter a label, such as Portfolio.", { exact: true })).toBeVisible();
  await expect.element(page.getByText("Enter a link address.", { exact: true })).toBeVisible();
  await expect.element(labelField).toHaveFocus();
  await waitForArrival();
  expect(sentBodies()).toEqual([]);
});

test("keeps what was typed when the kind changes", async () => {
  await renderContacts();
  await addButton.click();
  await emailField.fill("ada.example.test");

  await kindField.selectOptions("Website");
  await expect.element(linkField).toHaveValue("ada.example.test");
  await kindField.selectOptions("Phone");

  await expect.element(field("Phone number")).toHaveValue("ada.example.test");
});

test("asks for a label for Other only, keeps it through a change of the kind and sends it for Other only", async () => {
  const { listNow } = await renderContacts();
  await addButton.click();
  await expect.element(labelField).not.toBeInTheDocument();
  await kindField.selectOptions("Other");
  await labelField.fill("Talks");
  await linkField.fill("https://ada.example.test");
  await kindField.selectOptions("GitHub");
  await expect.element(labelField).not.toBeInTheDocument();
  await kindField.selectOptions("Other");
  await expect.element(labelField).toHaveValue("Talks");

  await kindField.selectOptions("GitHub");
  await save.click();

  await expect.element(addButton).toHaveFocus();
  expect(listNow()).toEqual([["GitHub", "https://ada.example.test"]]);
  expect(sentBodies()[0]).not.toHaveProperty("label");
});

test("edits in place and gives focus to Edit", async () => {
  const { listNow, announced } = await renderContacts({ library: mockFilledLibrary });
  const editTalks = button("Edit Talks https://ada.example.test/talks");

  await editTalks.click();
  await expect.element(page.getByRole("form", { name: "Edit contact", exact: true })).toBeVisible();
  await expect.element(kindField).toHaveValue("Other");
  await expect.element(kindField).toHaveFocus();
  await expect.element(editTalks).not.toBeInTheDocument();
  await labelField.fill("Slides");
  await save.click();

  await expect.element(button("Edit Slides https://ada.example.test/talks")).toHaveFocus();
  expect(listNow()).toEqual([
    ["E-mail", "ada@example.test"],
    ["Slides", "https://ada.example.test/talks"],
  ]);
  expect(announced()).toBe("Saved.");
  expect(sentLibraryRequests()).toEqual([
    {
      operation: "editContact",
      id: mockFilledLibrary.contacts[1]?.id,
      body: { version: 1, type: "Other", value: "https://ada.example.test/talks", label: "Slides" },
    },
  ]);
});

test("closes the unchanged form of a contact without a request", async () => {
  await renderContacts({ library: mockFilledLibrary });
  await editEmail.click();

  await save.click();

  await expect.element(editEmail).toHaveFocus();
  await waitForArrival();
  expect(sentBodies()).toEqual([]);
});

test("puts https:// before an address without a scheme", async () => {
  const { linksNow } = await renderContacts();
  await addButton.click();
  await kindField.selectOptions("Website");
  await linkField.fill(" ada.example.test/talks ");

  await save.click();

  await expect.element(addButton).toHaveFocus();
  expect(linksNow()).toEqual(["https://ada.example.test/talks"]);
});

test.for(["javascript:alert(1)", "data:text/html,x", "mailto:ada@example.test"])(
  "refuses the address %s and sends nothing",
  async (address) => {
    await renderContacts();
    await addButton.click();
    await kindField.selectOptions("Website");
    await linkField.fill(address);

    await save.click();

    await expect
      .element(page.getByText("Enter a web address, such as https://example.com.", { exact: true }))
      .toBeVisible();
    await expect.element(linkField).toHaveFocus();
    expect(sentBodies()).toEqual([]);
  },
);

test("shows a field error of the server on its field", async () => {
  await renderContacts({
    library: mockFilledLibrary,
    calls: { editContact: [{ field: "value", code: "InvalidEmail" }] },
  });
  await editEmail.click();
  await emailField.fill("grace@example.test");

  await save.click();

  await expect.element(emailField).toHaveAttribute("aria-invalid", "true");
  await expect.element(emailField).toHaveFocus();
  await expect.element(form.getByText(/e-mail address, such as/u)).toBeVisible();
  await expect.element(emailField).toHaveValue("grace@example.test");
});

test("a contact that is gone keeps the text, and Cancel takes the item off the page", async () => {
  const only = withContacts(mockFilledLibrary.contacts.slice(0, 1));
  const { queryClient, items } = await renderContacts({ library: only });
  await editEmail.click();
  await emailField.fill("grace@example.test");
  await applyLibraryMock({ library: withContacts([]) });

  await queryClient.refetchQueries();

  await expect.element(form.getByRole("alert")).toHaveTextContent(goneText);
  await expect.element(emailField).toHaveValue("grace@example.test");
  await expect.element(contacts.getByText(emptyText, { exact: true })).not.toBeInTheDocument();
  expect(items()).toHaveLength(1);

  await cancel.click();

  await expect.element(page.getByRole("heading", { name: "Contacts", exact: true })).toHaveFocus();
  await expect.element(contacts.getByText(emptyText, { exact: true })).toBeVisible();
  expect(items()).toEqual([]);
});

test.for(languageRows)(
  "an address of 1,000 characters breaks inside the card at 320 pixels: $language",
  async (row) => {
    onTestFinished(() => page.viewport(414, 896));
    await setLanguage(row.language);
    await page.viewport(320, 800);
    const value = `https://ada.example.test/${"a".repeat(975)}`;
    const long: ContactResponseDto = {
      id: testEmail.id,
      version: 1,
      createdAt: mockCreatedAt,
      type: "Other",
      value,
      label: "L".repeat(200),
    };
    const { items } = await renderContacts({ library: withContacts([long]) });
    await expect.element(page.getByText(row.edit, { exact: true }).first()).toBeVisible();

    const [item] = items();
    const card = item?.parentElement?.getBoundingClientRect();
    const right = Math.max(
      ...[...(item?.querySelectorAll("*") ?? [])].map((element) => element.getBoundingClientRect().right),
    );

    expect(right).toBeLessThanOrEqual((card?.right ?? 0) - 16);
    expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(320);
  },
);

test("shows 200 contacts on the page, in their order and with no paging", async () => {
  const many = Array.from({ length: 200 }, (_, index): ContactResponseDto => {
    const number = String(index).padStart(3, "0");
    return {
      id: `01980000-0000-7000-8000-000000000${number}`,
      version: 1,
      createdAt: mockCreatedAt,
      type: "Phone",
      value: number,
    };
  });
  const { listNow } = await renderContacts({ library: withContacts(many) });

  await expect.poll(listNow).toEqual(many.map(({ value }) => ["Phone", value]));

  await expect.element(addButton).toBeVisible();
});

const talks: ContactResponseDto = {
  id: "01980000-0000-7000-8000-000000000012",
  version: 1,
  createdAt: mockCreatedAt,
  type: "Other",
  value: "https://ada.example.test/talks",
  label: "Talks",
};

const threeContacts = withContacts([testEmail, talks, testPhone]);

const names = {
  email: "E-mail ada@example.test",
  talks: "Talks https://ada.example.test/talks",
  phone: "Phone +351 900 000 000",
};

const moveButtons = page.getByRole("button", { name: /^Move (?:up|down) /u });

const alert = page.getByRole("alert");

const failedText = "The server failed to answer. Try again.";

const offlineText = "The app cannot reach the server. Check your connection and try again.";

/**
 * Renders three contacts and starts a move of the first one, which the server holds.
 *
 * @param answer - What the order call answers once it is released.
 * @returns What {@link renderContacts} gives, and the kinds of the list as it stands; an open form has none.
 */
const startMove = async (answer: LibraryCallAnswer = "loading") => {
  const rendered = await renderContacts({ library: threeContacts, calls: { orderContacts: answer } });
  await button(`Move down ${names.email}`).click();
  const kindsNow = () => rendered.listNow().map(([kind]) => kind);
  await expect.poll(kindsNow).toEqual(["Talks", "E-mail", "Phone"]);
  await expect.poll(sentLibraryRequests).toHaveLength(1);

  return { ...rendered, kindsNow };
};

/**
 * Writes down what the page shows after each of its changes: the kinds of the list, and whether an alert stands.
 */
const watchSteps = (kindsNow: () => readonly unknown[]): readonly string[] => {
  const steps: string[] = [];
  const observer = new MutationObserver(() => {
    steps.push(`${kindsNow().join()} ${String(alert.elements().length)}`);
  });
  observer.observe(document.body, { childList: true, subtree: true });
  onTestFinished(() => {
    observer.disconnect();
  });
  return steps;
};

const gapUnder = (upper: Locator): number =>
  Math.round(alert.element().getBoundingClientRect().top - upper.element().getBoundingClientRect().bottom);

test("a move shows the new order at once, sends the whole list, and then follows the library again", async () => {
  const { queryClient, kindsNow } = await startMove();

  expect(sentLibraryRequests()).toEqual([
    { operation: "orderContacts", body: { ids: [talks.id, testEmail.id, testPhone.id] } },
  ]);
  releaseHeldLibraryRequests();

  await expect.element(button(`Move down ${names.email}`)).toHaveAttribute("aria-disabled", "false");
  expect(kindsNow()).toEqual(["Talks", "E-mail", "Phone"]);
  await expect.element(alert).not.toBeInTheDocument();
  await applyLibraryMock({ library: withContacts([testPhone, talks, testEmail]) });
  await queryClient.refetchQueries();
  await expect.poll(kindsNow).toEqual(["Phone", "Talks", "E-mail"]);
});

test("a move lets the move buttons of this list wait and nothing else", async () => {
  await startMove();

  await expect.poll(() => moveButtons.elements()).toHaveLength(6);
  const waiting = moveButtons.elements().map((element) => element.getAttribute("aria-disabled"));
  await button(`Move up ${names.phone}`).click({ force: true });

  expect(waiting).toEqual(Array.from({ length: 6 }, () => "true"));
  await expect.element(button(`Edit ${names.email}`)).toHaveAttribute("aria-disabled", "false");
  await expect.element(addButton).toHaveAttribute("aria-disabled", "false");
  await waitForArrival();
  expect(sentLibraryRequests()).toHaveLength(1);
});

test("two presses in one moment move the item once", async () => {
  await renderContacts({ library: threeContacts, calls: { orderContacts: "loading" } });
  const moveDown = button(`Move down ${names.email}`).element() as HTMLElement;

  moveDown.click();
  moveDown.click();

  await waitForArrival();
  expect(sentBodies()).toEqual([{ ids: [talks.id, testEmail.id, testPhone.id] }]);
});

test("a move announces the place, with the label of a contact of the kind Other", async () => {
  const { announced } = await renderContacts({ library: threeContacts });

  await button(`Move up ${names.phone}`).click();
  await expect.poll(announced).toBe("Phone: now 2 of 3.");
  await button(`Move down ${names.talks}`).click({ force: true });
  await button(`Move up ${names.talks}`).click();

  await expect.poll(announced).toBe("Talks: now 2 of 3.");
});

test("a move keeps focus on the pressed button, also when it has become unavailable", async () => {
  const { announced } = await renderContacts({ library: threeContacts });
  const moveUp = button(`Move up ${names.phone}`);

  await moveUp.click();
  await expect.poll(announced).toBe("Phone: now 2 of 3.");
  await expect.element(moveUp).toHaveFocus();
  await userEvent.keyboard("{Enter}");
  await expect.poll(announced).toBe("Phone: now 1 of 3.");

  await expect.element(moveUp).toHaveFocus();
  await expect.element(moveUp).toHaveAttribute("aria-disabled", "true");
  await userEvent.keyboard("{Enter}");
  await waitForArrival();
  expect(sentLibraryRequests()).toHaveLength(2);
});

test("a move leaves focus where the user put it meanwhile", async () => {
  const { announced, kindsNow } = await startMove();

  await button(`Edit ${names.phone}`).click();
  await field("Phone number").fill("+351 900 000 009");
  releaseHeldLibraryRequests();

  await expect.poll(announced).toBe("E-mail: now 2 of 3.");
  await expect.element(field("Phone number")).toHaveFocus();
  await expect.element(field("Phone number")).toHaveValue("+351 900 000 009");
  expect(kindsNow()).toEqual(["Talks", "E-mail", undefined]);
});

test.for([
  { answer: "failed", text: failedText, traceIds: 1 },
  { answer: "offline", text: offlineText, traceIds: 0 },
  { answer: "RateLimited", text: "Too many attempts. Wait a few minutes and try again.", traceIds: 0 },
] as const)(
  "a move that ends with $answer puts the order back and shows the kind with its trace id under the item, in one step",
  async ({ answer, text, traceIds }) => {
    const { kindsNow, items, announced } = await startMove({ late: answer });
    const steps = watchSteps(kindsNow);

    releaseHeldLibraryRequests();

    await expect.element(alert).toHaveTextContent(text);
    expect(new Set(steps)).toEqual(new Set(["E-mail,Talks,Phone 1"]));
    expect(items()[0]?.contains(alert.element())).toBe(true);
    expect(gapUnder(button(`Edit ${names.email}`))).toBe(16);
    expect(contacts.getByText(/^Trace ID: /u).elements()).toHaveLength(traceIds);
    await expect.element(button(`Move down ${names.email}`)).toHaveFocus();
    await expect.element(button(`Move down ${names.email}`)).toHaveAttribute("aria-disabled", "false");
    expect(announced()).toBe("");
  },
);

test("after a move without an answer the page shows the order the server holds", async () => {
  const { kindsNow } = await startMove({ late: "failed" });
  await applyLibraryMock({ library: withContacts([talks, testEmail, testPhone]) });

  releaseHeldLibraryRequests();

  await expect.element(alert).toHaveTextContent(failedText);
  await expect.poll(kindsNow).toEqual(["Talks", "E-mail", "Phone"]);
  await expect.element(button(`Move down ${names.email}`)).toHaveFocus();
  await expect.element(alert).toHaveTextContent(failedText);
});

test.for(["OrderChanged", "NotFound"] as const)(
  "a move refused with %s shows the stored order and says that the list changed",
  async (answer) => {
    const { kindsNow, items, announced } = await startMove({ late: answer });
    await applyLibraryMock({ library: withContacts([testPhone, testEmail]) });
    const steps = watchSteps(kindsNow);

    releaseHeldLibraryRequests();

    await expect.element(alert).toHaveTextContent(listChangedText);
    expect(new Set(steps)).toEqual(new Set(["Phone,E-mail 1"]));
    expect(items()[1]?.contains(alert.element())).toBe(true);
    await expect.element(button(`Move down ${names.email}`)).toHaveFocus();
    expect(announced()).toBe("");
  },
);

test.for(["OrderChanged", "NotFound"] as const)(
  "a move refused with %s of a contact that is gone says so under the heading, which gets focus",
  async (answer) => {
    const { kindsNow } = await startMove({ late: answer });
    await applyLibraryMock({ library: withContacts([testPhone]) });

    releaseHeldLibraryRequests();

    await expect.element(alert).toHaveTextContent(listChangedText);
    expect(kindsNow()).toEqual(["Phone"]);
    expect(gapUnder(contactsHeading)).toBe(16);
    await expect.element(contactsHeading).toHaveFocus();
    expect(moveButtons.elements()).toEqual([]);
  },
);

test("a refused move whose read fails puts the old order back and shows that failure", async () => {
  const { kindsNow } = await startMove({ late: "OrderChanged" });
  await applyLibraryMock({ library: "offline" });

  releaseHeldLibraryRequests();

  await expect.element(alert).toHaveTextContent(offlineText);
  expect(kindsNow()).toEqual(["E-mail", "Talks", "Phone"]);
  await expect.element(button(`Move down ${names.email}`)).toHaveFocus();
});

/**
 * The failed read is repeated twice, after 300 and 600 ms, before the move ends: too long for the usual wait.
 */
test("a move shows nothing when the read after a good move fails, and keeps the new order", async () => {
  const { kindsNow, announced } = await startMove();
  await applyLibraryMock({ library: "failed" });

  releaseHeldLibraryRequests();

  await expect.poll(announced, { timeout: 5000 }).toBe("E-mail: now 2 of 3.");
  expect(kindsNow()).toEqual(["Talks", "E-mail", "Phone"]);
  await expect.element(alert).not.toBeInTheDocument();
  await button(`Move down ${names.email}`).click();
  await expect.poll(() => sentBodies().at(-1)).toEqual({ ids: [talks.id, testPhone.id, testEmail.id] });
});

/**
 * Makes the page taller than the window and takes the help of the browser away, which not every browser gives.
 */
const makeRoomToScroll = async (): Promise<void> => {
  const { style } = document.documentElement;
  style.overflowAnchor = "none";
  document.body.style.paddingBottom = "2000px";
  onTestFinished(() => {
    style.overflowAnchor = "";
    document.body.style.paddingBottom = "";
    window.scrollTo(0, 0);
  });
  await page.viewport(414, 500);
  onTestFinished(() => page.viewport(414, 896));
};

test("scrolls the pressed button into view when its item leaves the window", async () => {
  await makeRoomToScroll();
  await renderContacts({ library: threeContacts });
  const moveDown = button(`Move down ${names.email}`);
  await expect.element(moveDown).toBeVisible();
  const bottomNow = () => moveDown.element().getBoundingClientRect().bottom;
  window.scrollBy({ top: bottomNow() - window.innerHeight + 8, behavior: "instant" });

  (moveDown.element() as HTMLElement).click();

  await expect.poll(sentLibraryRequests).toHaveLength(1);
  await expect.element(moveDown).toHaveFocus();
  expect(bottomNow()).toBeLessThanOrEqual(window.innerHeight);
});

test("brings the text of a failed move into the window, with the pressed button", async () => {
  await makeTallPage(300);
  await renderContacts({ library: threeContacts, calls: { orderContacts: { late: "failed" } } });
  const moveDown = button(`Move down ${names.email}`);
  await expect.element(moveDown).toBeVisible();
  const placeNow = () => moveDown.element().getBoundingClientRect().top + window.scrollY;
  const before = placeNow();
  await moveDown.click();
  await expect.poll(sentLibraryRequests).toHaveLength(1);
  await expect.element(moveDown).toHaveFocus();
  putAtLowerEdge(moveDown);
  window.scrollBy({ top: before - placeNow(), behavior: "instant" });

  releaseHeldLibraryRequests();

  await expect.element(alert).toHaveTextContent(failedText);
  await expect.poll(() => [alert, moveDown].map(isInSight)).toEqual([true, true]);
  await expect.element(moveDown).toHaveFocus();
});

const topOfForm = (): number => Math.round(form.element().getBoundingClientRect().top);

test("keeps an open form in its place when the text of a move comes above it", async () => {
  await makeRoomToScroll();
  await startMove({ late: "failed" });
  await button(`Edit ${names.phone}`).click();
  await expect.element(kindField).toHaveFocus();
  const top = topOfForm();

  releaseHeldLibraryRequests();

  await expect.element(alert).toHaveTextContent(failedText);
  expect(topOfForm()).toBe(top);
  expect(alert.element().getBoundingClientRect().top).toBeLessThan(top);
  await expect.element(kindField).toHaveFocus();
});

test("keeps an open form in its place when a refused move brings other items above it", async () => {
  await makeRoomToScroll();
  await startMove({ late: "OrderChanged" });
  await button(`Edit ${names.phone}`).click();
  await expect.element(kindField).toHaveFocus();
  await applyLibraryMock({ library: withContacts([testEmail, testPhone]) });
  const top = topOfForm();

  releaseHeldLibraryRequests();

  await expect.element(alert).toHaveTextContent(listChangedText);
  expect(topOfForm()).toBe(top);
});

test("puts the text of a move under the form when that form is on the moved item", async () => {
  const { items } = await startMove({ late: "failed" });
  await button(`Edit ${names.email}`).click();
  await expect.element(kindField).toHaveFocus();

  releaseHeldLibraryRequests();

  await expect.element(alert).toHaveTextContent(failedText);
  expect(items()[0]?.contains(alert.element())).toBe(true);
  expect(form.element().contains(alert.element())).toBe(false);
  expect(gapUnder(form)).toBe(16);
  await cancel.click();
  await expect.element(alert).not.toBeInTheDocument();
});

test("takes the text of a move away with the next move and with an opened form", async () => {
  await startMove({ late: "failed" });
  releaseHeldLibraryRequests();
  await expect.element(alert).toBeVisible();

  await applyLibraryMock({ calls: { orderContacts: "loading" } });
  await button(`Move up ${names.phone}`).click();
  await expect.element(alert).not.toBeInTheDocument();
  await applyLibraryMock({ calls: { orderContacts: "failed" } });
  releaseHeldLibraryRequests();
  await expect.element(button(`Move up ${names.phone}`)).toHaveAttribute("aria-disabled", "false");
  await button(`Move up ${names.phone}`).click();
  await expect.element(alert).toBeVisible();
  await addButton.click();

  await expect.element(kindField).toHaveFocus();
  await expect.element(alert).not.toBeInTheDocument();
});

test.for(["ok", "OrderChanged"] as const)(
  "a read after a move (%s) without the contact of an open form: the form says so and keeps its place",
  async (answer) => {
    await makeRoomToScroll();
    await page.viewport(414, 700);
    const { kindsNow } = await startMove(answer === "ok" ? "loading" : { late: answer });
    await button(`Edit ${names.phone}`).click();
    await field("Phone number").fill("+351 900 000 009");
    await applyLibraryMock({ library: withContacts([talks, testEmail]) });
    const top = topOfForm();

    releaseHeldLibraryRequests();

    await expect.element(form.getByRole("alert")).toHaveTextContent(goneText);
    expect(alert.elements()).toHaveLength(1);
    expect(topOfForm()).toBe(top);
    expect(kindsNow()).toEqual(answer === "ok" ? ["Talks", "E-mail", undefined] : ["E-mail", "Talks", undefined]);
    await expect.element(field("Phone number")).toHaveValue("+351 900 000 009");
    await expect.element(field("Phone number")).toHaveFocus();
  },
);

test.for(["ok", "OrderChanged"] as const)(
  "drops to the other account when the read after a move (%s) names another library",
  async (answer) => {
    const { announced, items } = await startMove(answer === "ok" ? "loading" : { late: answer });
    await applyAccountMock({ session: "signed-in-as-another" });
    await applyLibraryMock({ library: "empty" });

    releaseHeldLibraryRequests();

    await expect.element(contacts.getByText(emptyText, { exact: true })).toBeVisible();
    expect(items()).toEqual([]);
    await expect.element(alert).not.toBeInTheDocument();
    expect(announced()).toBe("");
    await expect.element(page.getByRole("heading", { level: 1 })).toHaveFocus();
  },
);

test("keeps an open question in its place when the text of a move comes above it", async () => {
  await makeRoomToScroll();
  await startMove({ late: "failed" });
  await button(`Delete ${names.phone}`).click();
  const question = page.getByRole("group", { name: /^Delete this contact/u });
  await expect.element(question).toHaveFocus();
  const topNow = () => Math.round(question.element().getBoundingClientRect().top);
  const top = topNow();

  releaseHeldLibraryRequests();

  await expect.element(alert).toHaveTextContent(failedText);
  expect(topNow()).toBe(top);
  await expect.element(question).toHaveFocus();
});

test("puts the text of a move under the question on the moved item, where a second Delete leaves it", async () => {
  await startMove({ late: "failed" });
  await button(`Delete ${names.email}`).click();
  const question = page.getByRole("group", { name: /^Delete this contact/u });
  await expect.element(question).toHaveFocus();

  releaseHeldLibraryRequests();

  await expect.element(alert).toHaveTextContent(failedText);
  expect(gapUnder(question)).toBe(16);
  await button(`Delete ${names.email}`).click();
  await expect.element(question).toHaveFocus();
  await expect.element(alert).toBeVisible();
  await button("Keep it").click();
  await expect.element(alert).not.toBeInTheDocument();
});

/**
 * Adds a contact and types another address while the add runs.
 *
 * @returns What {@link renderContacts} gives, with the form of the contact that was made on the page.
 */
const renderKeptAdd = async () => {
  const rendered = await renderContacts({ library: mockFilledLibrary, calls: { addContact: "loading" } });
  await addButton.click();
  await emailField.fill("grace@example.test");
  await save.click();
  await expect.poll(sentBodies).toHaveLength(1);
  await emailField.fill("hopper@example.test");
  releaseHeldLibraryRequests();
  await expect.element(form.getByRole("status")).toHaveTextContent(changedSinceText);

  return rendered;
};

test("a new contact that is typed on becomes the last item, and the page works around it", async () => {
  const { items, listNow } = await renderKeptAdd();

  expect(items()).toHaveLength(3);
  expect(items()[2]?.contains(form.element())).toBe(true);
  expect(listNow().slice(0, 2)).toEqual([
    ["E-mail", "ada@example.test"],
    ["Talks", "https://ada.example.test/talks"],
  ]);
  await expect.element(addButton).toHaveAttribute("aria-disabled", "false");

  await addButton.click();
  await expect
    .element(form.getByRole("alert"))
    .toHaveTextContent("This text is not saved yet. Save it or press Cancel first.");
  await expect.element(form.getByText(changedSinceText, { exact: true })).not.toBeInTheDocument();
  await expect.element(save).toHaveFocus();
  await expect.element(emailField).toHaveValue("hopper@example.test");

  await emailField.fill("grace@example.test");
  await addButton.click();
  await expect.element(page.getByRole("form", { name: "New contact", exact: true })).toBeVisible();
  await expect.element(emailField).toHaveValue("");
  expect(listNow()[2]).toEqual(["E-mail", "grace@example.test"]);
  expect(sentBodies()).toHaveLength(1);
});

test("a form that is typed on during two saves stays twice, and each save carries the last version", async () => {
  await renderKeptAdd();
  await applyLibraryMock({ calls: { editContact: "loading" } });

  await save.click();
  await expect.element(form.getByRole("status")).toHaveTextContent("Saving…");
  await expect.poll(sentBodies).toHaveLength(2);
  await emailField.fill("byron@example.test");
  await applyLibraryMock({ calls: { editContact: "ok" } });
  releaseHeldLibraryRequests();
  await expect.element(form.getByRole("status")).toHaveTextContent(changedSinceText);
  await save.click();

  await expect.element(button("Edit E-mail byron@example.test")).toHaveFocus();
  const operations = sentLibraryRequests().map(({ operation }) => operation);
  expect(operations).toEqual(["addContact", "editContact", "editContact"]);
  expect(sentBodies().slice(1)).toEqual([
    { version: 1, type: "Email", value: "hopper@example.test" },
    { version: 2, type: "Email", value: "byron@example.test" },
  ]);
});

test("a check that fails after the user typed on takes the saved text away", async () => {
  await renderKeptAdd();

  await emailField.fill("no address");
  await save.click();

  await expect.element(emailField).toHaveAttribute("aria-invalid", "true");
  await expect.element(form.getByText(changedSinceText, { exact: true })).not.toBeInTheDocument();
  expect(sentBodies()).toHaveLength(1);
});

test("a contact that was deleted elsewhere before the page could show it keeps its form and its text", async () => {
  const { items } = await renderContacts({ library: mockFilledLibrary, calls: { addContact: "loading" } });
  await addButton.click();
  await emailField.fill("grace@example.test");
  await save.click();
  await expect.poll(sentBodies).toHaveLength(1);
  await emailField.fill("hopper@example.test");
  await applyLibraryMock({ library: { late: mockFilledLibrary } });

  releaseHeldLibraryRequests();
  await expect.poll(libraryReads).toBe(2);
  releaseHeldLibraryRequests();

  await expect.element(form.getByRole("alert")).toHaveTextContent(goneText);
  await expect.element(emailField).toHaveValue("hopper@example.test");
  await expect.element(save).toHaveAttribute("aria-disabled", "true");
  expect(items()).toHaveLength(2);
  await applyLibraryMock({ library: mockFilledLibrary });
  await cancel.click();
  await expect.element(contactsHeading).toHaveFocus();
  await expect.element(form).not.toBeInTheDocument();
  expect(sentBodies()).toHaveLength(1);
});

test("Save mine over it keeps what is typed while it runs, and the next save carries the new version", async () => {
  await renderContacts({ library: mockFilledLibrary });
  await editEmail.click();
  await emailField.fill("grace@example.test");
  await applyLibraryMock({
    library: withContacts([{ ...testEmail, version: 6, value: "byron@example.test" }]),
    calls: { editContact: "ItemChanged" },
  });
  await save.click();
  await expect.element(form.getByRole("group", { name: "Saved now", exact: true })).toBeVisible();
  await applyLibraryMock({ calls: { editContact: "loading" } });

  await button("Save mine over it").click();
  await expect.poll(sentBodies).toHaveLength(2);
  await emailField.fill("hopper@example.test");
  await applyLibraryMock({ calls: { editContact: "ok" } });
  releaseHeldLibraryRequests();

  await expect.element(form.getByRole("status")).toHaveTextContent(changedSinceText);
  await expect.element(form.getByRole("group")).not.toBeInTheDocument();
  await save.click();
  await expect.element(button("Edit E-mail hopper@example.test")).toHaveFocus();
  expect(sentBodies()).toMatchObject([{ version: 1 }, { version: 6 }, { version: 7, value: "hopper@example.test" }]);
});
