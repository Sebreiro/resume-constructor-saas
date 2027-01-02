import { useRef, useState } from "react";
import type { RefObject } from "react";
import { expect, test, vi } from "vitest";
import { page, userEvent } from "vitest/browser";
import { mockCreatedAt, mockEmptyLibrary, mockFilledLibrary } from "@/api";
import type { LibraryChange, LibraryResponseDto } from "@/api";
import { pressByKey, renderScreen, waitForArrival } from "@/shared/testing";
import { TextField } from "@/shared/ui";
import { ItemForm, PageButton } from "./item-form";
import { useItemSave } from "./use-item-save";
import type { LibraryPage } from "./library-page";
import { useLibraryPage } from "./use-library-page";
import type { OpenPart } from "./use-open-part";

/**
 * What the form of the test page sends and gets back.
 */
type Save = (text: string) => Promise<LibraryChange<{ readonly version: number }>>;

interface TestFormProps {
  readonly page: LibraryPage;
  readonly part: OpenPart;
  readonly save: Save;
}

interface TestPageProps {
  readonly save: Save;
  readonly onMove: () => void;
}

const finishFirst = "This text is not saved yet. Save it or press Cancel first.";

const first = { spot: "edit", kind: "contact", id: "first" } as const;

const second = { spot: "edit", kind: "contact", id: "second" } as const;

const library: LibraryResponseDto = {
  ...mockEmptyLibrary,
  contacts: [first, second].map(({ id }) => ({
    id,
    version: 1,
    createdAt: mockCreatedAt,
    type: "Email",
    value: id,
    label: null,
  })),
};

/**
 * A form with one field, built as the form of any kind of item is.
 */
const TestForm = ({ page: libraryPage, part, save }: TestFormProps) => {
  const textRef: RefObject<HTMLInputElement | null> = useRef(null);
  const { values, form, lineOf, onChange } = useItemSave({
    page: libraryPage,
    part,
    fields: ["text"] as const,
    inputs: { text: textRef },
    find: () => ({ version: 1 }),
    valuesOf: () => ({ text: part.id ?? "" }),
    isSame: ({ text }) => text === part.id,
    requestOf: (typed) => typed,
    savedText: () => null,
    check: () => ({}),
    errorText: () => "",
    edit: ({ text }) => save(text),
    savedPlace: () => part,
  });

  return (
    <ItemForm title={`Form ${String(part.id)}`} form={form}>
      <TextField
        ref={textRef}
        label="Text"
        value={values.text}
        {...lineOf("text")}
        onChange={({ target }) => {
          onChange({ text: target.value }, ["text"]);
        }}
      />
    </ItemForm>
  );
};

/**
 * A page with two items that can be edited, and a button that does something else.
 */
const TestPage = ({ save, onMove }: TestPageProps) => {
  const [announced, setAnnounced] = useState("");
  const libraryPage = useLibraryPage(library, { announce: setAnnounced, onSavedNotRead: vi.fn() });
  const { openPart } = libraryPage;

  return (
    <>
      <p>{announced}</p>
      {[first, second].map((part) =>
        openPart.part?.id === part.id ? (
          <TestForm key={part.id} page={libraryPage} part={part} save={save} />
        ) : (
          <PageButton
            key={part.id}
            page={libraryPage}
            place={part}
            onPress={() => {
              openPart.open(part);
            }}
          >
            {`Edit ${part.id}`}
          </PageButton>
        ),
      )}
      <PageButton page={libraryPage} place={{ ...first, spot: "heading" }} onPress={onMove}>
        Move
      </PageButton>
    </>
  );
};

const button = (name: string) => page.getByRole("button", { name, exact: true });

const form = (name: string) => page.getByRole("form", { name, exact: true });

const field = page.getByLabelText("Text", { exact: true });

const alert = page.getByRole("alert");

/**
 * Renders the test page and opens its first form.
 *
 * @param save - What the save of a form does; it is not called when absent.
 * @returns The stand-in of the button that does something else.
 */
const renderOpen = async (save: Save = vi.fn<Save>()) => {
  const onMove = vi.fn<() => void>();
  await renderScreen(<TestPage save={save} onMove={onMove} />, { path: "/library" });
  await button("Edit first").click();
  await expect.element(field).toHaveFocus();

  return { onMove };
};

test("a press elsewhere closes an unchanged form and does what was pressed", async () => {
  const { onMove } = await renderOpen();

  await button("Edit second").click();
  await expect.element(form("Form second")).toBeVisible();
  await expect.element(form("Form first")).not.toBeInTheDocument();
  await expect.element(field).toHaveFocus();
  await button("Move").click();

  await expect.element(form("Form second")).not.toBeInTheDocument();
  expect(onMove).toHaveBeenCalledOnce();
});

test("a press elsewhere on a changed form does nothing but say so, and says it again for a second press", async () => {
  const { onMove } = await renderOpen();
  await field.fill("typed");

  await button("Move").click();
  await expect.element(alert).toHaveTextContent(finishFirst);
  await expect.element(button("Save")).toHaveFocus();
  const firstAlert = alert.element();
  await field.click();
  await button("Edit second").click();

  await expect.poll(() => alert.element() === firstAlert).toBe(false);
  await expect.element(alert).toHaveTextContent(finishFirst);
  await expect.element(button("Save")).toHaveFocus();
  await expect.element(field).toHaveValue("typed");
  await expect.element(form("Form second")).not.toBeInTheDocument();
  expect(onMove).not.toHaveBeenCalled();
});

test("a text that is typed back is no change", async () => {
  const { onMove } = await renderOpen();
  await field.fill("typed");
  await field.fill("first");

  await button("Move").click();

  await expect.element(form("Form first")).not.toBeInTheDocument();
  expect(onMove).toHaveBeenCalledOnce();
});

/**
 * Makes a save that ends when the test answers it.
 *
 * @returns The save, and the function that lets it end well.
 */
const heldSave = () => {
  let answer: (change: LibraryChange<{ readonly version: number }>) => void = () => undefined;
  const save = vi.fn<Save>(
    () =>
      new Promise((resolve) => {
        answer = resolve;
      }),
  );

  return {
    save,
    answer: () => {
      answer({ kind: "saved", item: { version: 2 }, library });
    },
  };
};

test("the sentence leaves with the next save, and every button waits while it runs", async () => {
  const { save, answer } = heldSave();
  const { onMove } = await renderOpen(save);
  await field.fill("typed");
  await button("Move").click();
  await expect.element(alert).toBeVisible();

  await button("Save").click();

  await expect.element(alert).not.toBeInTheDocument();
  await expect.element(page.getByText("Saving…", { exact: true })).toBeVisible();
  await expect.element(button("Edit second")).toHaveAttribute("aria-disabled", "true");
  await button("Edit second").click({ force: true });
  await button("Move").click({ force: true });
  await expect.element(alert).not.toBeInTheDocument();
  await expect.element(form("Form second")).not.toBeInTheDocument();
  expect(onMove).not.toHaveBeenCalled();

  await field.click();

  answer();
  await expect.element(button("Edit first")).toHaveFocus();
  await expect.element(page.getByText("Saved.", { exact: true })).toBeVisible();
  await expect.element(button("Edit second")).toHaveAttribute("aria-disabled", "false");
  expect(save).toHaveBeenCalledExactlyOnceWith("typed");
});

test("a save leaves focus on the button the user went to, also when that button waited for it", async () => {
  const { save, answer } = heldSave();
  await renderOpen(save);
  await field.fill("typed");
  await userEvent.keyboard("{Enter}");
  await expect.element(button("Edit second")).toHaveAttribute("aria-disabled", "true");
  button("Edit second").element().focus();
  await userEvent.keyboard("{Enter}");

  answer();

  await expect.element(page.getByText("Saved.", { exact: true })).toBeVisible();
  await expect.element(form("Form first")).not.toBeInTheDocument();
  await expect.element(button("Edit second")).toHaveAttribute("aria-disabled", "false");
  await expect.element(button("Edit second")).toHaveFocus();
  await expect.element(form("Form second")).not.toBeInTheDocument();
});

test("the library of another account after a save is not announced and moves no focus", async () => {
  const another = { ...mockFilledLibrary, libraryId: "01980000-0000-7000-8000-0000000000ff" };
  const save = vi.fn<Save>().mockResolvedValue({ kind: "saved", item: { version: 2 }, library: another });
  await renderOpen(save);
  await field.fill("typed");

  await pressByKey(button("Save"));

  await expect.poll(() => save.mock.calls).toEqual([["typed"]]);
  await waitForArrival();
  await expect.element(button("Save")).toHaveAttribute("aria-disabled", "false");
  await expect.element(button("Save")).toHaveFocus();
  await expect.element(page.getByText("Saved.", { exact: true })).not.toBeInTheDocument();
});
