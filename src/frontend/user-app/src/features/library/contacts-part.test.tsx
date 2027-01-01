import { expect, onTestFinished, test } from "vitest";
import { page, userEvent } from "vitest/browser";
import { applyAccountMock, applyLibraryMock, mockEmptyLibrary, mockFilledLibrary, sentLibraryRequests } from "@/api";
import type { ContactResponseDto, LibraryMock, LibraryResponseDto } from "@/api";
import { renderScreen, waitForArrival } from "@/shared/testing";
import { itemFormCases } from "./item-form-cases";
import { LibraryScreen } from "./library-screen";

const emptyText = "No contacts yet. Add an e-mail address, a phone number or a link.";

const goneText =
  "This is no longer in your library, so your text cannot be saved. Copy what you still need, then press Cancel.";

const emailId = "01980000-0000-7000-8000-000000000011";

const contacts = page.getByRole("region", { name: "Contacts", exact: true });

const button = (name: string) => page.getByRole("button", { name, exact: true });

const [addButton, save, cancel] = [button("Add a contact"), button("Save"), button("Cancel")];

const editEmail = button("Edit E-mail ada@example.test");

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
  await applyAccountMock({ session: "signed-in" });
  await applyLibraryMock(mock);
  const { screen, queryClient } = await renderScreen(<LibraryScreen />, { path: "/library" });
  await expect.element(contacts).toBeVisible();
  const items = (): HTMLElement[] => [...screen.container.querySelectorAll<HTMLElement>("li")];

  return {
    queryClient,
    items,
    listNow: () => items().map((item) => [...item.querySelectorAll("p[dir]")].map(({ textContent }) => textContent)),
    linksNow: () => [...screen.container.querySelectorAll("li a")].map((link) => link.getAttribute("href")),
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
  changed: {
    library: withContacts([
      { id: emailId, version: 6, type: "Email", value: "byron@example.test", label: null },
      ...mockFilledLibrary.contacts.slice(1),
    ]),
    savedText: "byron@example.test",
    version: 6,
    edit: page.getByRole("button", { name: /^Edit E-mail /u }),
  },
  gone: {
    what: "item",
    library: withContacts(mockFilledLibrary.contacts.slice(1)),
    focus: page.getByRole("heading", { name: "Contacts", exact: true }),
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
    return { id: `01980000-0000-7000-8000-00000000001${String(index)}`, version: 1, type: "Other", value };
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
  expect(Math.round(form.element().parentElement?.getBoundingClientRect().top ?? 0)).toBe(Math.round(top));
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

test.for(["en", "es"] as const)("an address of 1,000 characters breaks inside the card at 320 pixels: %s", async () => {
  onTestFinished(() => page.viewport(414, 896));
  await page.viewport(320, 800);
  const value = `https://ada.example.test/${"a".repeat(975)}`;
  const long: ContactResponseDto = { id: emailId, version: 1, type: "Other", value, label: "L".repeat(200) };
  const { items } = await renderContacts({ library: withContacts([long]) });
  await expect.poll(() => items().length).toBe(1);

  const [item] = items();
  const card = item?.parentElement?.getBoundingClientRect();
  const right = Math.max(
    ...[...(item?.querySelectorAll("*") ?? [])].map((element) => element.getBoundingClientRect().right),
  );

  expect(right).toBeLessThanOrEqual((card?.right ?? 0) - 16);
  expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(320);
});

test("shows 200 contacts on the page, in their order and with no paging", async () => {
  const many = Array.from({ length: 200 }, (_, index): ContactResponseDto => {
    const number = String(index).padStart(3, "0");
    return { id: `01980000-0000-7000-8000-000000000${number}`, version: 1, type: "Phone", value: number };
  });
  const { listNow } = await renderContacts({ library: withContacts(many) });

  await expect.poll(listNow).toEqual(many.map(({ value }) => ["Phone", value]));

  await expect.element(addButton).toBeVisible();
});
