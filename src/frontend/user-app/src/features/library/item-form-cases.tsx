import { useQuery } from "@tanstack/react-query";
import { Fragment } from "react";
import type { ReactElement } from "react";
import { expect, test } from "vitest";
import { page } from "vitest/browser";
import type { Locator } from "vitest/browser";
import {
  applyAccountMock,
  applyLibraryMock,
  libraryReads,
  releaseHeldLibraryRequests,
  sentLibraryRequests,
  sessionQueryOptions,
} from "@/api";
import type { LibraryOperationName, LibraryResponseDto } from "@/api";
import { renderScreen } from "@/shared/testing";

/**
 * For component tests only. The stored item of a form after another tab changed it.
 */
export interface ChangedItem {
  /** The library with the changed item. */
  readonly library: LibraryResponseDto;

  /** A text of the changed item, which the form shows beside the typed one. */
  readonly savedText: string;

  /** The version of the changed item. */
  readonly version: number;

  /** The "Edit" of the item, which has focus after each of the two choices. */
  readonly edit: Locator;
}

/**
 * For component tests only. What a form says when its item, or what a new item belongs to, is gone.
 */
export interface GoneItem {
  /** Whether the item of an edit is gone, or the job or the role of a new item. */
  readonly what: "item" | "parent";

  /** The library without it. */
  readonly library: LibraryResponseDto;

  /** The heading that has focus after "Cancel". */
  readonly focus: Locator;
}

/**
 * For component tests only. What one form of the library gives the shared cases.
 */
export interface ItemFormKind {
  /** The form in the names of the tests, such as "an edit of a contact". */
  readonly name: string;

  /** The page with the form. */
  readonly page: ReactElement;

  /** The operation that saves the form. */
  readonly operation: LibraryOperationName;

  /** The library at the start, with the item of an edit. */
  readonly library: LibraryResponseDto;

  /** Opens the form, and fills every field that the checks of the browser need beside the one of the test. */
  readonly open: () => Promise<void>;

  /** The field the test types in: a text field, or the area of a formatted text. */
  readonly field: Locator;

  /** What the test types. It passes the checks of the browser and stands nowhere else on the page. */
  readonly typed: string;

  /** The item after another tab changed it; left out for a form whose save is never refused so. */
  readonly changed?: ChangedItem;

  /** The end of an item that is gone; left out for a form that depends on nothing that can be deleted. */
  readonly gone?: GoneItem;
}

const goneTexts = {
  item: "This is no longer in your library, so your text cannot be saved. Copy what you still need, then press Cancel.",
  parent:
    "The job or the role this belongs to is no longer in your library, so your text cannot be saved. " +
    "Copy what you still need, then press Cancel.",
} as const;

const failedText = "The server failed to answer. Try again.";

const button = (name: string): Locator => page.getByRole("button", { name, exact: true });

const save = button("Save");

const form = page.getByRole("form");

const message = form.getByRole("alert");

/**
 * Reads what a field holds: a text field has a value, and the area of a formatted text has its text.
 */
const heldBy = (field: Locator): string | null => {
  const element = field.element();
  return element instanceof HTMLInputElement || element instanceof HTMLTextAreaElement
    ? element.value
    : element.textContent;
};

/**
 * Shows the page once the session is known and gives each account a page of its own, as the guard of the route does in
 * the app.
 */
const PageOfAccount = ({ children }: { readonly children: ReactElement }) => {
  const { data: session } = useQuery(sessionQueryOptions());

  return session === undefined ? null : <Fragment key={session.email}>{children}</Fragment>;
};

/**
 * For component tests only. Renders the page of a form for a signed-in user, as the app does for each account, opens
 * the form and types the text of its kind.
 *
 * @param kind - The form.
 * @returns What the rendered screen gives.
 */
export const renderTypedForm = async (kind: ItemFormKind) => {
  await applyAccountMock({ session: "signed-in" });
  await applyLibraryMock({ library: kind.library });
  const rendered = await renderScreen(<PageOfAccount>{kind.page}</PageOfAccount>, { path: "/library" });
  await kind.open();
  await kind.field.fill(kind.typed);

  return rendered;
};

/**
 * The save of a form whose library is not the one of the account any more, or whose item is gone.
 */
const refuse = async ({ operation }: ItemFormKind): Promise<void> => {
  await applyLibraryMock({ calls: { [operation]: "NotFound" } });
  await save.click();
};

/**
 * The cases of a save that finds nothing. The second one ends while its last save still asks for the session, so it
 * takes its page away first: the page would ask for the library of the signed-out session of the next test.
 */
const accountCases = (kind: ItemFormKind): void => {
  test(`${kind.name}, not found, another account: the page drops and the typed text is gone`, async () => {
    await renderTypedForm(kind);
    await applyAccountMock({ session: "signed-in-as-another" });
    await applyLibraryMock({ library: "empty" });

    await refuse(kind);

    await expect.element(form).not.toBeInTheDocument();
    await expect.poll(libraryReads).toBeGreaterThan(1);
    await expect.element(page.getByRole("alert")).not.toBeInTheDocument();
    expect(document.body.textContent).not.toContain(kind.typed);
    expect(sentLibraryRequests()).toHaveLength(1);
  });

  test.for(["signed-in", "failed"] as const)(
    `${kind.name}, not found, the session answers %s: says what it knows and keeps the typed text`,
    async (session) => {
      const { screen } = await renderTypedForm(kind);
      await applyAccountMock({ session });
      const isGone = kind.gone !== undefined;

      await refuse(kind);

      await expect.element(message).toHaveTextContent(isGone ? goneTexts[kind.gone.what] : failedText);
      expect(form.getByText("Trace ID: 00-mock-trace-02", { exact: true }).elements()).toHaveLength(isGone ? 0 : 1);
      await expect.element(save).toHaveAttribute("aria-disabled", String(isGone));
      await expect.element(save).toHaveFocus();
      expect(heldBy(kind.field)).toBe(kind.typed);
      expect(libraryReads()).toBe(1);

      await save.click({ force: isGone });
      await expect.poll(() => sentLibraryRequests().length).toBe(isGone ? 1 : 2);
      expect(heldBy(kind.field)).toBe(kind.typed);
      await screen.unmount();
    },
  );
};

const goneCase = (kind: ItemFormKind, { what, library, focus }: GoneItem): void => {
  test(`${kind.name}, the ${what} is gone: Cancel reads the library and focus goes to what is left`, async () => {
    await renderTypedForm(kind);
    await refuse(kind);
    await expect.element(message).toHaveTextContent(goneTexts[what]);
    await applyLibraryMock({ library: { late: library } });

    await button("Cancel").click();

    await expect.element(form.getByRole("status")).toHaveTextContent("Loading your library…");
    await expect.element(button("Cancel")).toHaveFocus();
    await expect.element(button("Cancel")).toHaveAttribute("aria-disabled", "true");
    expect(heldBy(kind.field)).toBe(kind.typed);
    await expect.poll(libraryReads).toBe(2);
    releaseHeldLibraryRequests();

    await expect.element(focus).toHaveFocus();
    await expect.element(form).not.toBeInTheDocument();
  });
};

const changedCases = (kind: ItemFormKind, { library, savedText, version, edit }: ChangedItem): void => {
  const renderChanged = async (): Promise<void> => {
    await renderTypedForm(kind);
    await applyLibraryMock({ library, calls: { [kind.operation]: "ItemChanged" } });
    await save.click();
    const block = form.getByRole("group", { name: "Saved now", exact: true });
    await expect.element(block.getByText(savedText, { exact: true })).toBeVisible();
    expect(heldBy(kind.field)).toBe(kind.typed);
  };

  test(`${kind.name}, changed elsewhere: shows both texts and keeps the saved one`, async () => {
    await renderChanged();

    await button("Use the saved text").click();

    await expect.element(edit).toHaveFocus();
    await expect.element(page.getByText(savedText, { exact: true })).toBeVisible();
    expect(sentLibraryRequests()).toHaveLength(1);
  });

  test(`${kind.name}, changed elsewhere: shows both texts and saves the typed one over the shown one`, async () => {
    await renderChanged();
    await applyLibraryMock({ calls: { [kind.operation]: "ok" } });

    await button("Save mine over it").click();

    await expect.element(edit).toHaveFocus();
    const [refused, sent] = sentLibraryRequests().map(({ body }) => body);
    expect(sent).toEqual({ ...Object(refused), version });
  });
};

/**
 * For component tests only. The cases every form of the library passes, whatever it holds: the save of a form whose
 * account, item or parent is another one or gone by then, and the save over a change of another tab. The test file of a
 * kind calls it once for each of its forms, at its top level.
 *
 * @param kind - The form, and what it can say.
 */
export const itemFormCases = (kind: ItemFormKind): void => {
  accountCases(kind);
  if (kind.gone !== undefined) {
    goneCase(kind, kind.gone);
  }
  if (kind.changed !== undefined) {
    changedCases(kind, kind.changed);
  }
};
