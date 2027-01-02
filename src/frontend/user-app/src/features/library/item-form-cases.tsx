import { useQuery } from "@tanstack/react-query";
import type { QueryClient } from "@tanstack/react-query";
import { Fragment, StrictMode } from "react";
import type { ReactElement } from "react";
import { expect, onTestFinished, test } from "vitest";
import { page, userEvent } from "vitest/browser";
import type { Locator } from "vitest/browser";
import {
  applyAccountMock,
  applyLibraryMock,
  libraryQueryOptions,
  libraryReads,
  releaseHeldLibraryRequests,
  sentLibraryRequests,
  sessionQueryOptions,
} from "@/api";
import type { LibraryOperationName, LibraryResponseDto } from "@/api";
import { pressByKey, renderScreen } from "@/shared/testing";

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
  /** Whether the item of an edit is gone, or the item a new one belongs to. */
  readonly what: "item" | "parent";

  /** The library without it. */
  readonly library: LibraryResponseDto;

  /** The heading that has focus after "Cancel". */
  readonly focus: Locator;
}

/**
 * For component tests only. What the form is once its item was stored while the user typed on: the form of that item.
 */
export interface KeptForm {
  /** The operation of its next save. */
  readonly operation: LibraryOperationName;

  /** The version that save carries: the one the first save stored. */
  readonly version: number;

  /** The title of the form. */
  readonly title: string;

  /** The "Edit" of the item, which has focus after that save and after "Cancel". */
  readonly edit: Locator;

  /** The end of the item when it is deleted elsewhere before that save; left out for the profile. */
  readonly gone?: Pick<GoneItem, "library" | "focus">;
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

  /** What the form is after a save during which the user typed on. */
  readonly kept: KeptForm;

  /** The item after another tab changed it; left out for a form whose save is never refused so. */
  readonly changed?: ChangedItem;

  /** The end of an item that is gone; left out for a form that depends on nothing that can be deleted. */
  readonly gone?: GoneItem;
}

const goneTexts = {
  item: "This is no longer in your library, so your text cannot be saved. Copy what you still need, then press Cancel.",
  parent:
    "This belongs to something that is no longer in your library, so your text cannot be saved. " +
    "Copy what you still need, then press Cancel.",
} as const;

const failedText = "The server failed to answer. Try again.";

const button = (name: string): Locator => page.getByRole("button", { name, exact: true });

const save = button("Save");

const form = page.getByRole("form");

const message = form.getByRole("alert");

/**
 * Finds a text of the stored item in the choice after a conflict.
 */
const savedNow = (text: string): Locator =>
  form.getByRole("group", { name: "Saved now", exact: true }).getByText(text, { exact: true });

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
 * Makes the page a strict one, as in the app: in development React takes each new part off the page once and puts it
 * back. WebKit cannot move a form without taking it out of the page. When React does so in the step of a key, the key
 * stands in its place and the cursor goes to the end. That is so in development only, so the page is none there.
 */
const AppMode = "moveBefore" in Element.prototype ? StrictMode : Fragment;

/**
 * For component tests only. Renders the page of a form for a signed-in user, as the app does for each account, opens
 * the form and types the text of its kind.
 *
 * @param kind - The form.
 * @returns What the rendered screen gives, and what the field held when the form opened.
 */
export const renderTypedForm = async (kind: ItemFormKind) => {
  await applyAccountMock({ session: "signed-in" });
  await applyLibraryMock({ library: kind.library });
  const strictPage = (
    <AppMode>
      <PageOfAccount>{kind.page}</PageOfAccount>
    </AppMode>
  );
  const rendered = await renderScreen(strictPage, { path: "/library" });
  await kind.open();
  await expect.element(kind.field).toBeVisible();
  const first = heldBy(kind.field) ?? "";
  await kind.field.fill(kind.typed);

  return { ...rendered, first };
};

/**
 * The save of a form whose library is not the one of the account any more, or whose item is gone.
 */
const refuse = async ({ operation }: ItemFormKind, press: () => Promise<void> = () => save.click()): Promise<void> => {
  await applyLibraryMock({ calls: { [operation]: "NotFound" } });
  await press();
};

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
      await renderTypedForm(kind);
      await applyAccountMock({ session });
      const isGone = kind.gone !== undefined;

      await refuse(kind, () => pressByKey(save));

      await expect.element(message).toHaveTextContent(isGone ? goneTexts[kind.gone.what] : failedText);
      expect(form.getByText("Trace ID: 00-mock-trace-02", { exact: true }).elements()).toHaveLength(isGone ? 0 : 1);
      await expect.element(save).toHaveAttribute("aria-disabled", String(isGone));
      await expect.element(save).toHaveFocus();
      expect(heldBy(kind.field)).toBe(kind.typed);
      expect(libraryReads()).toBe(1);

      await save.click({ force: isGone });
      await expect.poll(() => sentLibraryRequests().length).toBe(isGone ? 1 : 2);
      expect(heldBy(kind.field)).toBe(kind.typed);
    },
  );
};

/**
 * The keyboard presses "Cancel" here, because its focus is the point of the case. Safari gives a button that is pressed
 * with the pointer no focus. Nothing is lost by that: the next Tab goes on from the pressed button, and after the read
 * focus goes to the same heading.
 */
const goneCase = (kind: ItemFormKind, { what, library, focus }: GoneItem): void => {
  test(`${kind.name}, the ${what} is gone: Cancel reads the library and focus goes to what is left`, async () => {
    await renderTypedForm(kind);
    await refuse(kind);
    await expect.element(message).toHaveTextContent(goneTexts[what]);
    await expect.element(save).toHaveFocus();
    await applyLibraryMock({ library: { late: library } });

    await userEvent.keyboard("{Tab}{Enter}");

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
    await expect.element(savedNow(savedText)).toBeVisible();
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
 * For the form of a stored item: the server stored the text, or another one came meanwhile, and the page got no answer.
 */
const unansweredCase = (kind: ItemFormKind, { library, savedText }: ChangedItem): void => {
  test(`${kind.name}, stored without an answer, then typed back: Save asks the server`, async () => {
    const { first } = await renderTypedForm(kind);
    await applyLibraryMock({ calls: { [kind.operation]: "failed" }, library });
    await save.click();
    await expect.element(message).toHaveTextContent(failedText);
    await expect.poll(libraryReads).toBe(2);
    await applyLibraryMock({ calls: { [kind.operation]: "ok" } });
    await kind.field.fill(first);

    await save.click();

    await expect.element(savedNow(savedText)).toBeVisible();
    expect(heldBy(kind.field)).toBe(first);
    const versions = sentLibraryRequests().map(({ body }) => (body as { readonly version: number }).version);
    expect(versions).toEqual([kind.kept.version - 1, kind.kept.version - 1]);
  });
};

/**
 * For component tests only. The text of a form that was saved while the user typed on.
 */
export const changedSinceText = "What you wrote first is saved. What you changed after that is not saved yet.";

/**
 * Writes down each state of the page from the next press of Enter on: how many forms it has, whether focus is in one,
 * and what the message of the form says. The same state twice in a row is written down once.
 */
const recordForm = (container: Element): (() => readonly string[]) => {
  const stateNow = (): string => {
    const forms = [...container.querySelectorAll("form")];
    const texts = forms.flatMap((element) =>
      [...element.querySelectorAll("[role='status'], [role='alert']")].map(({ textContent }) => textContent),
    );
    const hasFocus = forms.some((element) => element.contains(document.activeElement));
    return `${String(forms.length)} form, focus ${hasFocus ? "in" : "out"}: ${texts.join("")}`;
  };
  const states: string[] = [];
  const write = (): void => {
    states.push(stateNow());
  };
  const observer = new MutationObserver(write);
  const start = ({ key }: KeyboardEvent): void => {
    if (key === "Enter") {
      document.removeEventListener("keydown", start, { capture: true });
      write();
      observer.observe(container, { childList: true, subtree: true, attributes: true, characterData: true });
    }
  };
  document.addEventListener("keydown", start, { capture: true });
  return () => {
    observer.disconnect();
    return states.filter((state, index) => state !== states[index - 1]);
  };
};

/**
 * Saves the form, with "Save" or in another way, and waits until its request runs, which ends with
 * {@link releaseHeldLibraryRequests}.
 */
const holdSave = async (
  { operation }: ItemFormKind,
  press: () => Promise<void> = () => save.click(),
): Promise<void> => {
  await applyLibraryMock({ calls: { [operation]: "loading" } });
  await press();
  await expect.poll(() => sentLibraryRequests().length).toBe(1);
};

/**
 * Saves the form with Enter, so focus is in the field all the time, and types into it while the save runs, before its
 * last character: the answer of the save comes between two keys.
 *
 * @param kind - The form.
 * @returns What the rendered screen gives, what the field holds then, and the states of the page on the way.
 */
const renderKept = async (kind: ItemFormKind) => {
  const rendered = await renderTypedForm(kind);
  const statesNow = recordForm(rendered.screen.container);
  await holdSave(kind, () => userEvent.keyboard("{Enter}"));
  await userEvent.keyboard("{End}{ArrowLeft}b");

  const typing = userEvent.keyboard("cdefghijklmnopqrstuvw");
  releaseHeldLibraryRequests();
  await typing;
  await applyLibraryMock({ calls: { [kind.operation]: "ok" } });
  await expect.element(form.getByRole("status")).toHaveTextContent(changedSinceText);
  await userEvent.keyboard("xyz");

  const typed = `${kind.typed.slice(0, -1)}bcdefghijklmnopqrstuvwxyz${kind.typed.slice(-1)}`;
  await expect.poll(() => heldBy(kind.field)).toBe(typed);
  return { ...rendered, typed, statesNow };
};

/**
 * Reads what is said outside the form, which is the text of the announcement region.
 */
const announcedNow = (container: Element): string =>
  [...container.querySelectorAll("[role='status']:not(form *)")].map(({ textContent }) => textContent).join("");

/**
 * Counts how often the library on the page holds a whole text.
 */
const countStored = (queryClient: QueryClient, text: string): number =>
  JSON.stringify(queryClient.getQueryData(libraryQueryOptions().queryKey)).split(`"${text}"`).length - 1;

const typedOnCases = (kind: ItemFormKind): void => {
  const { operation, version, title, edit } = kind.kept;

  test(`${kind.name}, typed on while the save ran: no key is lost, and Save edits the stored item`, async () => {
    const { screen, queryClient, typed, statesNow } = await renderKept(kind);

    await expect.element(kind.field).toHaveFocus();
    expect(statesNow()).toEqual([
      "1 form, focus in: ",
      "1 form, focus in: Saving…",
      `1 form, focus in: ${changedSinceText}`,
    ]);
    expect(announcedNow(screen.container)).toBe("");
    await expect.element(page.getByRole("form", { name: title, exact: true })).toBeVisible();
    await expect.element(save).toHaveAttribute("aria-disabled", "false");
    await expect.element(button("Cancel")).toHaveAttribute("aria-disabled", "false");
    expect([sentLibraryRequests().length, libraryReads()]).toEqual([1, 2]);

    await save.click();

    await expect.element(edit).toHaveFocus();
    await expect.element(form).not.toBeInTheDocument();
    expect(sentLibraryRequests().map((sent) => sent.operation)).toEqual([kind.operation, operation]);
    expect(sentLibraryRequests()[1]?.body).toMatchObject({ version });
    expect([countStored(queryClient, typed), countStored(queryClient, kind.typed)]).toEqual([1, 0]);
  });

  test(`${kind.name}, typed on while the save ran: Cancel drops only what came after the save`, async () => {
    const { queryClient, typed } = await renderKept(kind);

    await button("Cancel").click();

    await expect.element(edit).toHaveFocus();
    await expect.element(form).not.toBeInTheDocument();
    expect([countStored(queryClient, typed), countStored(queryClient, kind.typed)]).toEqual([0, 1]);
    expect([sentLibraryRequests().length, libraryReads()]).toEqual([1, 2]);
  });
};

const typedOnEndCases = (kind: ItemFormKind): void => {
  test(`${kind.name}, typed back to what was sent while the save ran: the form closes`, async () => {
    const { screen } = await renderTypedForm(kind);
    await holdSave(kind);
    await kind.field.fill(`${kind.typed}s`);
    await kind.field.fill(kind.typed);

    releaseHeldLibraryRequests();

    await expect.element(form).not.toBeInTheDocument();
    expect(announcedNow(screen.container)).toMatch(/^(?:Added|Saved)\.$/u);
    expect(sentLibraryRequests()).toHaveLength(1);
  });

  test(`${kind.name}, typed on while the save ran, and the library cannot be read: the form leaves`, async () => {
    await renderTypedForm(kind);
    await holdSave(kind);
    await kind.field.fill(`${kind.typed}s`);
    await applyLibraryMock({ library: "NotFound" });

    releaseHeldLibraryRequests();

    await expect.element(form).not.toBeInTheDocument();
    await expect.element(page.getByRole("alert")).toBeVisible();
    expect(sentLibraryRequests()).toHaveLength(1);
  });
};

const keptGoneCase = (kind: ItemFormKind, { library, focus }: NonNullable<KeptForm["gone"]>): void => {
  const { operation } = kind.kept;

  test(`${kind.name}, typed on while the save ran, then deleted elsewhere: Save adds nothing`, async () => {
    const { typed } = await renderKept(kind);
    await applyLibraryMock({ library, calls: { [operation]: "NotFound" } });

    await save.click();

    await expect.element(message).toHaveTextContent(goneTexts.item);
    expect(heldBy(kind.field)).toBe(typed);
    expect(sentLibraryRequests().map((sent) => sent.operation)).toEqual([kind.operation, operation]);
    await expect.element(save).toHaveAttribute("aria-disabled", "true");
    await button("Cancel").click();
    await expect.element(focus).toHaveFocus();
    await expect.element(form).not.toBeInTheDocument();
  });
};

/**
 * For component tests only. Makes the page longer than the window on both sides and sets the size of the window, until
 * the test ends.
 *
 * @param height - The height of the window in pixels.
 */
export const makeTallPage = async (height: number): Promise<void> => {
  const { style } = document.body;
  style.paddingBlock = "2000px";
  onTestFinished(async () => {
    style.paddingBlock = "";
    window.scrollTo(0, 0);
    await page.viewport(414, 896);
  });
  await page.viewport(414, height);
};

/**
 * For component tests only. Scrolls the page until the lower edge of an element is the one of the window, so what comes
 * under it is out of sight.
 *
 * @param part - The element.
 */
export const putAtLowerEdge = (part: Locator): void => {
  const { bottom } = part.element().getBoundingClientRect();
  window.scrollBy({ top: Math.ceil(bottom) - window.innerHeight, behavior: "instant" });
};

/**
 * For component tests only. Tells whether the whole of an element is in the window.
 *
 * @param part - The element.
 * @returns Whether no part of its height is above or below the window. A part of a pixel does not count.
 */
export const isInSight = (part: Locator): boolean => {
  const { top, bottom, height } = part.element().getBoundingClientRect();
  return height > 0 && top > -1 && bottom < window.innerHeight + 1;
};

/**
 * For component tests only. Tells whether the whole height of the cursor is in the window.
 *
 * @returns Whether it is; `false` when there is no cursor.
 */
export const isCursorInSight = (): boolean => {
  const { top, bottom } = document.getSelection()?.getRangeAt(0).getClientRects()[0] ?? new DOMRect(0, -1);
  return top >= 0 && bottom <= window.innerHeight;
};

/**
 * Presses Enter in the field of the form while "Save" stands at the lower edge of the window, so the message that comes
 * is out of sight unless the page is scrolled.
 *
 * @param kind - The form.
 */
const saveAtLowerEdge = async (kind: ItemFormKind): Promise<void> => {
  await expect.element(kind.field).toHaveFocus();
  putAtLowerEdge(save);
  await userEvent.keyboard("{Enter}");
};

const conflictChoice = button("Save mine over it");

const inSightCases = (kind: ItemFormKind): void => {
  const answers = [
    { answer: "failed", text: failedText, library: kind.library },
    ...(kind.gone === undefined
      ? []
      : [{ answer: "NotFound", text: goneTexts[kind.gone.what], library: kind.library } as const]),
  ] as const;

  test.for(answers)(`${kind.name}, $answer: the message is in the window`, async ({ answer, text }) => {
    await makeTallPage(300);
    await renderTypedForm(kind);
    await applyLibraryMock({ calls: { [kind.operation]: answer } });

    await saveAtLowerEdge(kind);

    await expect.element(message).toHaveTextContent(text);
    await expect.poll(() => isInSight(message)).toBe(true);
    await expect.element(kind.field).toHaveFocus();
  });

  test(`${kind.name}, typed on while the save ran: the message is in the window`, async () => {
    await makeTallPage(300);
    await renderTypedForm(kind);
    await holdSave(kind, () => saveAtLowerEdge(kind));
    await userEvent.keyboard("s");
    putAtLowerEdge(save);

    releaseHeldLibraryRequests();

    const status = form.getByRole("status");
    await expect.element(status).toHaveTextContent(changedSinceText);
    await expect.poll(() => isInSight(status)).toBe(true);
    await expect.element(kind.field).toHaveFocus();
  });
};

const conflictInSightCases = (kind: ItemFormKind, { library }: ChangedItem): void => {
  const renderConflict = async (height: number): Promise<void> => {
    await makeTallPage(height);
    await renderTypedForm(kind);
    await applyLibraryMock({ library, calls: { [kind.operation]: "ItemChanged" } });
    await saveAtLowerEdge(kind);
    await expect.element(conflictChoice).toBeInTheDocument();
  };

  test(`${kind.name}, changed elsewhere: the whole choice is in a window with the height for it`, async () => {
    await renderConflict(600);

    await expect.poll(() => [message, conflictChoice].map(isInSight)).toEqual([true, true]);
    await expect.element(kind.field).toHaveFocus();
  });

  test(`${kind.name}, changed elsewhere: a lower window shows the text from its first line`, async () => {
    await renderConflict(150);

    await expect.poll(() => Math.floor(message.element().getBoundingClientRect().top)).toBe(0);
    expect(isInSight(message)).toBe(true);
    await expect.element(kind.field).toHaveFocus();
  });
};

/**
 * For component tests only. The cases every form of the library passes, whatever it holds: a text that is typed while
 * the save runs, the save of a form whose account, item or parent is another one or gone by then, the save over a
 * change of another tab, and the place of the message of each in the window. The test file of a kind calls it once for
 * each of its forms, at its top level.
 *
 * @param kind - The form, and what it can say.
 */
export const itemFormCases = (kind: ItemFormKind): void => {
  typedOnCases(kind);
  typedOnEndCases(kind);
  if (kind.kept.gone !== undefined) {
    keptGoneCase(kind, kind.kept.gone);
  }
  accountCases(kind);
  inSightCases(kind);
  if (kind.gone !== undefined) {
    goneCase(kind, kind.gone);
  }
  if (kind.changed !== undefined) {
    changedCases(kind, kind.changed);
    if (kind.kept.version > 1) {
      unansweredCase(kind, kind.changed);
    }
    conflictInSightCases(kind, kind.changed);
  }
};
