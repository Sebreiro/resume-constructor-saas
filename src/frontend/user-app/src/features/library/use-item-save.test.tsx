import { useQuery } from "@tanstack/react-query";
import { useRef } from "react";
import type { RefObject } from "react";
import { expect, onTestFinished, test, vi } from "vitest";
import { page, userEvent } from "vitest/browser";
import {
  sentLibraryRequests,
  useAddContact,
  useAddRole,
  useEditContact,
  useEditRole,
  libraryQueryOptions,
  applyAccountMock,
  applyLibraryMock,
  libraryReads,
  mockCreatedAt,
  mockFilledLibrary,
  releaseHeldLibraryRequests,
} from "@/api";
import type {
  ContactResponseDto,
  LibraryChange,
  LibraryOperationName,
  LibraryResponseDto,
  RoleResponseDto,
} from "@/api";
import { setLanguage } from "@/shared/i18n";
import { AnnouncementRegion, LoadBlock, useAnnouncement } from "@/shared/page-parts";
import { expectRequestProblem, pressByKey, requestKindCases, waitForArrival } from "@/shared/testing";
import { TextField } from "@/shared/ui";
import { ItemForm, PageButton } from "./item-form";
import { changedSinceText, itemFormCases, renderTypedForm } from "./item-form-cases";
import type { ItemFormKind } from "./item-form-cases";
import { isAnyButton } from "./library-screen";
import { renderWithLibrary } from "./library-test-page";
import { useItemSave } from "./use-item-save";
import type { LibraryOpenPart, LibraryPage } from "./library-page";
import type { LibraryPlace } from "./use-library-focus";
import { useLibraryPage } from "./use-library-page";

const itemGone =
  "This is no longer in your library, so your text cannot be saved. Copy what you still need, then press Cancel.";

const parentGone =
  "This belongs to something that is no longer in your library, so your text cannot be saved. " +
  "Copy what you still need, then press Cancel.";

const changedText =
  "This was changed in another tab or on another device after you opened it. " +
  "Your text is not saved yet. Choose which one to keep.";

/**
 * The texts of the longest messages of a form, in both languages.
 */
const longTexts = {
  en: {
    "gone.parent": parentGone,
    "conflict.changed": changedText,
    "problem.full":
      "There is no room for another item. A list can hold 200 items and the library 2,000. " +
      "Delete something you no longer need first.",
  },
  es: {
    "gone.parent":
      "Esto pertenece a algo que ya no está en tu biblioteca, así que tu texto no se puede guardar. " +
      "Copia lo que aún necesites y después pulsa Cancelar.",
    "conflict.changed":
      "Esto se cambió en otra pestaña o en otro dispositivo después de que lo abrieras. " +
      "Tu texto aún no está guardado. Elige cuál conservar.",
    "problem.full":
      "No hay sitio para otro elemento. Una lista puede tener 200 elementos y la biblioteca 2000. " +
      "Elimina primero algo que ya no necesites.",
  },
} as const;

/**
 * How wide the content of a card is on a page of 320 pixels.
 */
const cardPx = 238;

const contactId = "01980000-0000-7000-8000-000000000011";

const jobId = "01980000-0000-7000-8000-000000000021";

const withoutContact: LibraryResponseDto = { ...mockFilledLibrary, contacts: mockFilledLibrary.contacts.slice(1) };

const withoutJob: LibraryResponseDto = { ...mockFilledLibrary, jobs: [] };

const contactAs = (version: number, value: string): LibraryResponseDto => ({
  ...withoutContact,
  contacts: [
    { id: contactId, version, createdAt: mockCreatedAt, type: "Email", value, label: null },
    ...withoutContact.contacts,
  ],
});

/**
 * An item of the test form: a contact by its value, or a role by its title.
 */
interface TestItemValues {
  /** Its id. */
  readonly id: string;

  /** Its version. */
  readonly version: number;

  /** What the one field of the form holds. */
  readonly value: string;
}

const testItemOf = (item: ContactResponseDto | RoleResponseDto): TestItemValues => ({
  id: item.id,
  version: item.version,
  value: "title" in item ? item.title : item.value,
});

const editPart: LibraryOpenPart = { spot: "edit", kind: "contact", id: contactId };

/**
 * The edit of a contact that no library of the test holds.
 */
const missingPart: LibraryOpenPart = { ...editPart, id: "01980000-0000-7000-8000-000000000019" };

const addPart: LibraryOpenPart = { spot: "add", kind: "contact" };

const addRolePart: LibraryOpenPart = { spot: "add", kind: "role", id: jobId };

/**
 * Stands for a field that holds something apart from the values, as the field of a formatted text holds the address of
 * a link. It gives the value the field adds in that moment; nothing stops the save.
 */
const settleField = vi.fn<() => string | undefined>();

/**
 * Gives the error a save rejects with in place of a request, for a failure the mock worker cannot make.
 */
const failSave = vi.fn<() => Error | undefined>();

interface TestFormProps {
  readonly page: LibraryPage;
  readonly part: LibraryOpenPart;
}

/**
 * Sends the text of the test form with the calls of its kind: the value of a contact, or the title of a role.
 */
const useTestCalls = ({ page: { library }, part: { kind, id = "" } }: TestFormProps) => {
  const [addContact, editContact, addRole, editRole] = [useAddContact(), useEditContact(), useAddRole(), useEditRole()];
  const contactOf = (value: string) => ({ type: "Email", value }) as const;
  const roleOf = (title: string) => ({ title, start: "2020" });
  const answered = async (
    send: () => Promise<LibraryChange<ContactResponseDto | RoleResponseDto>>,
  ): Promise<LibraryChange<TestItemValues>> => {
    const error = failSave();
    if (error !== undefined) {
      throw error;
    }
    const change = await send();
    return { ...change, item: testItemOf(change.item) };
  };

  return {
    add: ({ value }: Pick<TestItemValues, "value">) =>
      answered(() =>
        kind === "role"
          ? addRole({ jobId: id, data: roleOf(value) })
          : addContact({ data: { libraryId: library.libraryId, ...contactOf(value) } }),
      ),
    edit: ({ value }: Pick<TestItemValues, "value">, stored: TestItemValues) =>
      answered(() =>
        kind === "role"
          ? editRole({ roleId: stored.id, data: { version: stored.version, ...roleOf(value) } })
          : editContact({ contactId: stored.id, data: { version: stored.version, ...contactOf(value) } }),
      ),
  };
};

/**
 * A form with one field, for a contact and for a new role of a job.
 */
const TestForm = ({ page: libraryPage, part }: TestFormProps) => {
  const calls = useTestCalls({ page: libraryPage, part });
  const textRef: RefObject<HTMLInputElement | null> = useRef(null);
  const { values, form, lineOf, onChange } = useItemSave({
    page: libraryPage,
    part,
    fields: ["value"] as const,
    inputs: { value: textRef },
    find: ({ contacts }) => {
      const found = part.spot === "edit" ? contacts.find(({ id }) => id === part.id) : undefined;
      return found && testItemOf(found);
    },
    valuesOf: (item) => ({ value: item?.value ?? "" }),
    isSame: ({ value }, item) => value === (item?.value ?? ""),
    requestOf: ({ value }) => value.trim(),
    savedText: ({ value }) => <p>{value}</p>,
    settle: () => {
      const settled = settleField();
      if (settled !== undefined) {
        onChange({ value: settled }, []);
      }
      return settled !== undefined;
    },
    check: () => ({}),
    errorText: () => "",
    ...calls,
    savedPlace: () => part,
  });

  return (
    <ItemForm title="Test form" form={form}>
      <TextField
        ref={textRef}
        label="Text"
        value={values.value}
        {...lineOf("value")}
        onChange={({ target }) => {
          settleField.mockReturnValue(target.value);
          onChange({ value: target.value }, ["value"]);
        }}
      />
    </ItemForm>
  );
};

/**
 * One form of the test page, or the button that opens it.
 */
const TestItem = ({ page: libraryPage, part, name }: TestFormProps & { readonly name: string }) => {
  const { openPart } = libraryPage;
  const open = (): void => {
    openPart.open(part);
  };

  return openPart.opened === part ? (
    <TestForm page={libraryPage} part={part} />
  ) : (
    <PageButton page={libraryPage} place={part} onPress={open}>
      {name}
    </PageButton>
  );
};

/**
 * A page with a list of contacts and a job, and a button for each form of the test.
 */
const TestParts = ({ library }: { readonly library: LibraryResponseDto }) => {
  const { announceRef, announce } = useAnnouncement();
  const libraryPage = useLibraryPage(library, { announce, onSavedNotRead: vi.fn() });
  const { focus, library: shown } = libraryPage;
  const headingOf = (place: Omit<LibraryPlace, "spot">) => ({
    id: focus.idOf({ ...place, spot: "heading" }),
    tabIndex: -1,
  });
  const parts = [
    { part: editPart, text: "Edit contact" },
    { part: missingPart, text: "Edit a missing contact" },
    { part: addPart, text: "Add contact" },
    { part: addRolePart, text: "Add role" },
  ];

  return (
    <>
      <AnnouncementRegion announceRef={announceRef} emptiesOn={isAnyButton} />
      <h2 {...headingOf({ kind: "contact" })}>Contacts</h2>
      <ul style={{ overflowWrap: "anywhere" }}>
        {shown.contacts.map(({ id, value }) => (
          <li key={id}>{value}</li>
        ))}
      </ul>
      <h2 {...headingOf({ kind: "job" })}>Work experience</h2>
      {shown.jobs.map(({ id, company }) => (
        <h3 key={id} {...headingOf({ kind: "job", id })}>
          {company}
        </h3>
      ))}
      {parts.map(({ part, text: name }) => (
        <TestItem key={name} page={libraryPage} part={part} name={name} />
      ))}
    </>
  );
};

/**
 * The library page with the test parts: the load block stands in their place while the library is not there.
 */
const TestPage = () => {
  const { data, error, isFetching, errorUpdateCount } = useQuery(libraryQueryOptions());

  return data === undefined || error !== null ? (
    <LoadBlock
      failure={error ?? undefined}
      failedTimes={errorUpdateCount}
      isAsking={isFetching}
      onTryAgain={vi.fn()}
      loadingText="Loading your library…"
    />
  ) : (
    <TestParts key={data.libraryId} library={data} />
  );
};

const form = page.getByRole("form", { name: "Test form", exact: true });

const button = (name: string) => page.getByRole("button", { name, exact: true });

const [save, cancel] = [button("Save"), button("Cancel")];

const message = form.getByRole("alert");

const field = page.getByLabelText("Text", { exact: true });

const heading = (name: string) => page.getByRole("heading", { name, exact: true });

const contact = page.getByText("ada@example.test", { exact: true });

const kindOf = (
  name: string,
  buttonText: string,
  operation: LibraryOperationName,
  editOperation: LibraryOperationName,
): ItemFormKind => ({
  name,
  page: <TestPage />,
  operation,
  library: mockFilledLibrary,
  open: () => button(buttonText).click(),
  field,
  typed: "a text that nobody saved",
  kept: { operation: editOperation, version: 1, title: "Test form", edit: button(buttonText) },
});

const editKind: ItemFormKind = {
  ...kindOf("an edit", "Edit contact", "editContact", "editContact"),
  kept: { operation: "editContact", version: 2, title: "Test form", edit: button("Edit contact") },
  changed: {
    library: contactAs(5, "grace@example.test"),
    savedText: "grace@example.test",
    version: 5,
    edit: button("Edit contact"),
  },
  gone: { what: "item", library: withoutContact, focus: heading("Contacts") },
};

const addRoleKind: ItemFormKind = {
  ...kindOf("an add under a job", "Add role", "addRole", "editRole"),
  gone: { what: "parent", library: withoutJob, focus: heading("Work experience") },
};

const addKind = kindOf("an add under nothing", "Add contact", "addContact", "editContact");

itemFormCases(editKind);

itemFormCases(addRoleKind);

itemFormCases(addKind);

/**
 * Renders the form of a stored contact that is gone, with the text that says so.
 *
 * @returns What {@link renderTypedForm} returns.
 */
const renderGone = async () => {
  const rendered = await renderTypedForm(editKind);
  await applyLibraryMock({ calls: { editContact: "NotFound" } });
  await save.click();
  await expect.element(message).toHaveTextContent(itemGone);

  return rendered;
};

const expectTyped = () => expect.element(field).toHaveValue(editKind.typed);

test("asks the session before it says anything about the item, and keeps the progress text meanwhile", async () => {
  const { screen } = await renderTypedForm(editKind);
  await applyAccountMock({ session: "loading" });
  await applyLibraryMock({ calls: { editContact: "NotFound" } });

  await save.click();
  await expect.poll(() => sentLibraryRequests().length).toBe(1);
  await waitForArrival();

  await expect.element(form.getByRole("status")).toHaveTextContent("Saving…");
  await expect.element(message).not.toBeInTheDocument();
  await expect.element(cancel).toHaveAttribute("aria-disabled", "true");
  await screen.unmount();
});

test("a gone item cannot be saved", async () => {
  await renderGone();

  await expect.element(save).toHaveAccessibleDescription(itemGone);
  await userEvent.keyboard("{Enter}");
  await field.click();
  await userEvent.keyboard("{Enter}");
  await waitForArrival();

  expect([sentLibraryRequests().length, libraryReads()]).toEqual([1, 1]);
  await expect.element(message).toHaveTextContent(itemGone);
  await expectTyped();
});

test("a gone item stays in its place until Cancel, and leaves the page with the form in one step", async () => {
  const { screen } = await renderGone();
  await expect.element(contact).toBeVisible();
  await applyLibraryMock({ library: withoutContact });
  const seen: string[] = [];
  const observer = new MutationObserver(() => {
    const isOpen = screen.container.querySelector("form") !== null;
    const isListed = screen.container.textContent.includes("ada@example.test");
    seen.push(`form ${String(isOpen)}, item ${String(isListed)}`);
  });
  observer.observe(screen.container, { childList: true, subtree: true });

  await cancel.click();

  await expect.element(heading("Contacts")).toHaveFocus();
  observer.disconnect();
  expect([...new Set(seen)]).toEqual(["form true, item true", "form false, item false"]);
  await expect.element(page.getByText("https://ada.example.test/talks", { exact: true })).toBeVisible();
});

test("a failed read after Cancel of a gone item shows the load block with the text of that failure", async () => {
  await renderGone();
  await applyLibraryMock({ library: "offline" });

  await cancel.click();

  await expect
    .element(page.getByRole("alert"))
    .toHaveTextContent("The app cannot reach the server. Check your connection and try again.");
  await expect.element(form).not.toBeInTheDocument();
});

test("Cancel of a gone item drops the page when the library is the one of another account", async () => {
  await renderTypedForm(editKind);
  await applyAccountMock({ session: "failed" });
  await applyLibraryMock({ calls: { editContact: "NotFound" } });
  await save.click();
  await expect.element(message).toHaveTextContent(itemGone);
  await applyAccountMock({ session: "signed-in-as-another" });
  await applyLibraryMock({ library: "empty" });

  await cancel.click();

  await expect.element(form).not.toBeInTheDocument();
  await expect.element(contact).not.toBeInTheDocument();
  await expect.element(heading("Contacts")).toBeVisible();
  await expect.element(heading("Contacts")).not.toHaveFocus();
});

test("a press elsewhere says again that the item is gone and gives focus to Cancel", async () => {
  await renderGone();
  const first = message.element();
  await field.fill("ada@example.test");

  await button("Add contact").click();

  await expect.element(cancel).toHaveFocus();
  await expect.poll(() => message.element() === first).toBe(false);
  await expect.element(message).toHaveTextContent(itemGone);
  await expect.element(form).toBeVisible();
});

test("an item that is missing from the library read after a change elsewhere is gone", async () => {
  await renderTypedForm(editKind);
  await applyLibraryMock({ library: withoutContact, calls: { editContact: "ItemChanged" } });

  await save.click();

  await expect.element(message).toHaveTextContent(itemGone);
  await expect.element(button("Save mine over it")).not.toBeInTheDocument();
  await expect.element(contact).toBeVisible();
  await expectTyped();
});

test.for([
  { end: "not found", calls: { editContact: "NotFound" } },
  { end: "missing from the read", library: withoutContact, calls: { editContact: "ItemChanged" } },
] as const)("Save mine over it, gone: takes the choice away and gives focus to Save: $end", async (mock) => {
  await renderTypedForm(editKind);
  await applyLibraryMock({ library: contactAs(5, "grace@example.test"), calls: { editContact: "ItemChanged" } });
  await save.click();
  await expect.element(message).toHaveTextContent(changedText);
  await applyLibraryMock(mock);
  button("Save mine over it").element().focus();

  await userEvent.keyboard("{Enter}");

  await expect.element(message).toHaveTextContent(itemGone);
  await expect.element(save).toHaveFocus();
  await expect.element(save).toHaveAttribute("aria-disabled", "true");
  await expect.element(form.getByRole("group")).not.toBeInTheDocument();
  await expectTyped();
});

test.for([
  { kind: editKind, library: withoutContact, text: itemGone, focus: heading("Contacts") },
  { kind: addRoleKind, library: withoutJob, text: parentGone, focus: heading("Work experience") },
])(
  "a library read for another reason without what the open form needs waits for Cancel: $kind.name",
  async ({ kind, library, text, focus }) => {
    const { queryClient, screen } = await renderTypedForm(kind);
    const shown = () => [...screen.container.querySelectorAll("li, h3")].map(({ textContent }) => textContent);
    const before = shown();
    await applyLibraryMock({ library });

    await queryClient.refetchQueries({ queryKey: libraryQueryOptions().queryKey });

    await expect.element(message).toHaveTextContent(text);
    await expect.element(field).toHaveFocus();
    await expectTyped();
    await expect.element(save).toHaveAttribute("aria-disabled", "true");
    expect(shown()).toEqual(before);

    await cancel.click();
    await expect.element(focus).toHaveFocus();
    expect(shown().length).toBeLessThan(before.length);
  },
);

test("an item that is missing from the library read after a failed save is gone, and no failure is shown", async () => {
  await renderTypedForm(editKind);
  await applyLibraryMock({ library: { late: withoutContact }, calls: { editContact: "failed" } });
  await save.click();
  await expect.element(message).toHaveTextContent("The server failed to answer. Try again.");
  const first = message.element();
  await expect.poll(libraryReads).toBe(2);

  releaseHeldLibraryRequests();

  await expect.element(message).toHaveTextContent(itemGone);
  expect(message.element()).not.toBe(first);
  await expect.element(form.getByText(/Trace ID/u)).not.toBeInTheDocument();
});

test.for(requestKindCases)("shows a failed save with its text, and Save tries again: $kind", async (row) => {
  await renderTypedForm(editKind);
  failSave.mockReturnValueOnce(row.error);

  await pressByKey(save);

  await expectRequestProblem(form, row);
  await expectTyped();
  await expect.element(save).toHaveFocus();
  await save.click();
  await expect.element(button("Edit contact")).toHaveFocus();
  expect(sentLibraryRequests().map(({ body }) => body)).toMatchObject([{ value: editKind.typed, version: 1 }]);
});

/**
 * Saves the contact without an answer and types its first text again. The server stored the change all the same.
 */
const typeBackAfterNoAnswer = async (): Promise<void> => {
  const { first } = await renderTypedForm(editKind);
  await applyLibraryMock({ library: contactAs(2, editKind.typed), calls: { editContact: "failed" } });
  await save.click();
  await expect.element(message).toHaveTextContent("The server failed to answer. Try again.");
  await expect.element(page.getByText(editKind.typed, { exact: true })).toBeVisible();
  await applyLibraryMock({ calls: { editContact: "ok" } });
  await field.fill(first);
};

test("a text typed back after a save without an answer is not saved for sure: a press elsewhere is held", async () => {
  await typeBackAfterNoAnswer();

  await button("Add contact").click();

  await expect.element(message).toHaveTextContent("This text is not saved yet. Save it or press Cancel first.");
  await expect.element(save).toHaveFocus();
  await expect.element(field).toHaveValue("ada@example.test");
});

test("Cancel after a save without an answer leaves the page with what the server stored", async () => {
  await typeBackAfterNoAnswer();

  await cancel.click();

  await expect.element(button("Edit contact")).toHaveFocus();
  await expect.element(page.getByText(editKind.typed, { exact: true })).toBeVisible();
  await expect.element(contact).not.toBeInTheDocument();
  expect(sentLibraryRequests()).toHaveLength(1);
});

test("a stored item after a save without an answer is the start again: the same text is no change", async () => {
  await typeBackAfterNoAnswer();
  await save.click();
  await expect.element(message).toHaveTextContent(changedText);
  await applyLibraryMock({ calls: { editContact: "loading" } });
  await button("Save mine over it").click();
  await expect.poll(() => sentLibraryRequests().length).toBe(3);
  await field.fill("later@example.test");
  releaseHeldLibraryRequests();
  await expect.element(form.getByRole("status")).toHaveTextContent(changedSinceText);
  await field.fill("ada@example.test");

  await save.click();

  await expect.element(button("Edit contact")).toHaveFocus();
  expect(sentLibraryRequests()).toHaveLength(3);
});

test.for(
  (
    [
      { kind: addRoleKind, answer: "NotFound", key: "gone.parent" },
      { kind: editKind, answer: "ItemChanged", key: "conflict.changed" },
      { kind: addKind, answer: "LibraryFull", key: "problem.full" },
    ] as const
  ).flatMap((row) => (["en", "es"] as const).map((language) => ({ ...row, language }))),
)(
  "the longest message wraps inside the form at 320 pixels and moves no button: $key, $language",
  async ({ kind, answer, key, language }) => {
    onTestFinished(() => page.viewport(414, 896));
    await page.viewport(320, 640);
    await renderTypedForm({ ...kind, page: <div style={{ width: cardPx }}>{kind.page}</div> });
    await setLanguage(language);
    const formElement = page.getByRole("form").element();
    const buttons = [...formElement.querySelectorAll("button")];
    const topOf = (element: Element): number => element.getBoundingClientRect().top;
    const topsNow = () => buttons.map((element) => topOf(element) - topOf(formElement));
    const before = topsNow();
    await applyLibraryMock({ library: contactAs(5, "W".repeat(200)), calls: { [kind.operation]: answer } });

    buttons[0]?.click();

    await expect.element(page.getByRole("alert")).toHaveTextContent(longTexts[language][key]);
    expect(topsNow()).toEqual(before);
    expect(formElement.scrollWidth).toBeLessThanOrEqual(cardPx);
    expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(320);
  },
);

test("a field that holds something apart hands it over before the save, and can stop it", async () => {
  await renderTypedForm(editKind);
  settleField.mockReturnValue(undefined);

  await save.click();
  await waitForArrival();
  expect(sentLibraryRequests()).toEqual([]);
  settleField.mockReturnValue("settled");
  await applyLibraryMock({ library: contactAs(5, "grace@example.test"), calls: { editContact: "ItemChanged" } });
  await save.click();

  await expect.element(message).toHaveTextContent(changedText);
  settleField.mockReturnValue(undefined);
  await button("Save mine over it").click();
  await waitForArrival();
  expect(sentLibraryRequests().map(({ body }) => body)).toMatchObject([{ value: "settled", version: 1 }]);
  settleField.mockReturnValue("settled again");
  await applyLibraryMock({ calls: { editContact: "ok" } });
  await button("Save mine over it").click();

  await expect.element(button("Edit contact")).toHaveFocus();
  expect(sentLibraryRequests()[1]?.body).toMatchObject({ value: "settled again", version: 5 });
});

test("the edit of an item without a stored one is a fault, and never an add", async () => {
  const logged = vi.spyOn(console, "error").mockReturnValue();
  onTestFinished(() => {
    logged.mockRestore();
  });
  await renderWithLibrary(<TestPage />, { library: mockFilledLibrary });

  await button("Edit a missing contact").click();

  await expect.element(page.getByText("An edit needs the stored item and its version.", { exact: true })).toBeVisible();
  await expect.element(form).not.toBeInTheDocument();
});
