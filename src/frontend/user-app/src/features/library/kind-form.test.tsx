import { useRef } from "react";
import type { RefObject } from "react";
import { expect, test, vi } from "vitest";
import { page, userEvent } from "vitest/browser";
import {
  applyLibraryMock,
  libraryReads,
  releaseHeldLibraryRequests,
  sentLibraryRequests,
  useAddContact,
  useEditContact,
} from "@/api";
import type { ContactResponseDto } from "@/api";
import { waitForArrival } from "@/shared/testing";
import { TextField } from "@/shared/ui";
import { changedSinceText } from "./item-form-cases";
import type { ItemKind } from "./item-kind";
import { KindForm } from "./kind-form";
import { libraryKinds } from "./library-kinds";
import type { LibraryPage } from "./library-page";
import { useLibraryTexts } from "./library-texts";
import { button, LibraryTestPage, renderWithLibrary } from "./library-test-page";

interface TestValues {
  readonly value: string;
}

const requestOf = ({ value }: TestValues) => ({ type: "Email", value: value.trim() }) as const;

/**
 * The smallest kind of item: a contact with its address only.
 */
const testKind: ItemKind<ContactResponseDto, TestValues, "value"> = {
  place: libraryKinds.contact,
  fields: ["value"],
  newTitle: "contacts.new",
  editTitle: "contacts.edit",
  isHeaded: false,
  valuesOf: (contact) => ({ value: contact?.value ?? "" }),
  isSame: ({ value }, contact) => value === (contact?.value ?? ""),
  requestOf,
  check: () => ({}),
  savedText: ({ value }) => <p>{value}</p>,
  useErrorText: () => {
    const { fieldErrorText } = useLibraryTexts();
    return (field, error) => fieldErrorText(field, error);
  },
  useFields: () => {
    const valueRef: RefObject<HTMLInputElement | null> = useRef(null);
    return {
      inputs: { value: valueRef },
      draw: ({ values: { value }, lineOf, onChange }) => (
        <TextField
          {...lineOf("value")}
          ref={valueRef}
          label="Address"
          value={value}
          onChange={(event) => {
            onChange({ value: event.target.value }, ["value"]);
          }}
        />
      ),
    };
  },
  useCalls: () => {
    const [addContact, editContact] = [useAddContact(), useEditContact()];
    return {
      add: (values, libraryId) => addContact({ data: { libraryId, ...requestOf(values) } }),
      edit: (values, { id, version }) => editContact({ contactId: id, data: { version, ...requestOf(values) } }),
    };
  },
};

/**
 * The props of {@link TestForm}.
 */
interface TestFormProps {
  readonly page: LibraryPage;

  readonly kind: typeof testKind;
}

/**
 * The form of a test kind while it is open, as the page draws it, or the button that opens it for a new item.
 */
const TestForm = ({ page: libraryPage, kind }: TestFormProps) => {
  const { part, openings, open } = libraryPage.openPart;

  return part === undefined || part.spot === "delete" ? (
    <button
      onClick={() => {
        open({ spot: "add", kind: "contact" });
      }}
    >
      Open
    </button>
  ) : (
    <KindForm key={openings} page={libraryPage} part={part} kind={kind} />
  );
};

/**
 * Renders the page with the form of a test kind, and opens the form of a new item.
 */
const openNewItem = async (kind: typeof testKind): Promise<void> => {
  await renderWithLibrary(<LibraryTestPage>{(shown) => <TestForm page={shown} kind={kind} />}</LibraryTestPage>, {});
  await button("Open").click();
  await expect.element(field).toBeVisible();
};

const form = (name: string) => page.getByRole("form", { name, exact: true });

const field = page.getByLabelText("Address", { exact: true });

/**
 * Opens the form of a new item, types an address and saves it with Enter. The save runs until the test ends it.
 *
 * @returns The input.
 */
const holdNewItem = async (): Promise<Element> => {
  await openNewItem(testKind);
  await expect.element(field).toHaveFocus();
  await applyLibraryMock({ calls: { addContact: "loading" } });
  await field.fill("ada@example.test");
  await userEvent.keyboard("{Enter}");
  await expect.poll(() => sentLibraryRequests().length).toBe(1);
  return field.element();
};

test("the form of a new item becomes the form of the stored one and stays the same form", async () => {
  const input = await holdNewItem();
  await expect.element(form("New contact")).toBeVisible();
  await userEvent.keyboard("{End}{ArrowLeft}s");

  releaseHeldLibraryRequests();

  await expect.element(form("Edit contact").getByRole("status")).toHaveTextContent(changedSinceText);
  await userEvent.keyboard("s");
  await expect.element(field).toHaveFocus();
  await expect.element(field).toHaveValue("ada@example.tessst");
  expect(field.element()).toBe(input);

  await button("Save").click();

  await expect.element(button("Open")).toBeVisible();
  const [added, edited] = sentLibraryRequests();
  expect([added?.operation, edited?.operation]).toEqual(["addContact", "editContact"]);
  expect(edited?.body).toEqual({ type: "Email", value: "ada@example.tessst", version: 1 });
});

test("while a save runs the fields can be changed, Save waits and Enter sends nothing", async () => {
  await holdNewItem();

  await expect.element(button("Save")).toHaveAttribute("aria-disabled", "true");
  await expect.element(field).toBeEnabled();
  await userEvent.keyboard("s{Enter}");
  await button("Save").click({ force: true });
  await waitForArrival();

  await expect.element(field).toHaveValue("ada@example.tests");
  expect([sentLibraryRequests().length, libraryReads()]).toEqual([1, 1]);
  releaseHeldLibraryRequests();
  await expect.element(form("Edit contact")).toBeVisible();
});

test("a kind enters its first field itself, and finishes a field before the values are checked", async () => {
  const [enter, settle] = [vi.fn<() => void>(), vi.fn(() => false)];
  const { useFields } = testKind;
  await openNewItem({ ...testKind, useFields: () => ({ ...useFields(), enter, settle }) });

  expect(enter).toHaveBeenCalledOnce();
  await expect.element(field).not.toHaveFocus();

  await button("Save").click();
  settle.mockReturnValue(true);
  expect(sentLibraryRequests()).toEqual([]);
  await button("Save").click();

  await expect.element(button("Open")).toBeVisible();
  expect(settle).toHaveBeenCalledTimes(2);
  expect(sentLibraryRequests()).toHaveLength(1);
});

test.for(["add", "edit"] as const)("draws nothing at %s without an id, for a kind under another one", async (spot) => {
  const ownedKind = { ...testKind, place: { parent: "job", listsOf: () => [] } } as const;
  const { screen } = await renderWithLibrary(
    <LibraryTestPage>
      {(shown) => (
        <>
          <p>Shown</p>
          <KindForm page={shown} part={{ spot, kind: "role" }} kind={ownedKind} />
        </>
      )}
    </LibraryTestPage>,
    {},
  );

  await expect.element(page.getByText("Shown", { exact: true })).toBeVisible();
  expect(screen.container.querySelector("form")).toBeNull();
});
