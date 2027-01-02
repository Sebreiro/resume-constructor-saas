import type { ReactElement } from "react";
import { expect, onTestFinished, test } from "vitest";
import { page, userEvent } from "vitest/browser";
import type { Locator } from "vitest/browser";
import type { Language } from "@/shared/i18n";
import { renderScreen, waitForArrival } from "@/shared/testing";
import { applyAccountMock, applyLibraryMock, releaseHeldLibraryRequests, sentLibraryRequests } from "@/api";
import type { LibraryCallAnswer, LibraryOperationName, LibraryResponseDto } from "@/api";

/**
 * For component tests only. A stored item of a list, with the name its buttons end with, such as "Acme Corp" in "Edit
 * Acme Corp". The name stays the same when the item moves.
 *
 * @typeParam Item - A stored item.
 */
export interface NamedItem<Item> {
  /** The item. */
  readonly item: Item;

  /** Its name. */
  readonly name: string;
}

/**
 * For component tests only. What a list of the library gives the shared cases.
 *
 * @typeParam Item - A stored item.
 */
export interface ListSection<Item> {
  /** The list in the names of the tests, such as "the contacts". */
  readonly name: string;

  /** The page with the list. */
  readonly page: ReactElement;

  /** Three stored items. The name of the third one holds `<b>`, which the page shows as it was typed. */
  readonly items: readonly [NamedItem<Item>, NamedItem<Item>, NamedItem<Item>];

  /** Makes the library whose list holds these items and no other list holds two. */
  readonly libraryWith: (items: readonly Item[]) => LibraryResponseDto;

  /** The operation that sends the order. */
  readonly order: LibraryOperationName;

  /** The operation that deletes an item. */
  readonly remove: LibraryOperationName;

  /** The id of the item the list stands in; left out for a list of the page. */
  readonly ownerId?: string;

  /** The whole name of the add button. */
  readonly addName: string;

  /** Gives the text that says the new place of the first item. */
  readonly movedText: (position: number, total: number) => string;

  /** Gives the question of the kind before the delete of an item with a name; {@link wholeQuestion} adds the rest. */
  readonly questionOf: (name: string) => string;

  /** The text of the red button. */
  readonly confirmText: string;

  /** The heading of the list, which has focus after a delete. */
  readonly heading: Locator;
}

const leavesResumes: Readonly<Record<Language, string>> = {
  en: "It also disappears from every resume that shows it.",
  es: "También desaparece de los currículums que incluyen este elemento.",
};

/**
 * For component tests only. Gives the whole text of a delete question, which every kind of item ends with the same
 * sentence: that the item also leaves the resumes.
 *
 * @param question - The question of the kind.
 * @param language - The language of the question; English when left out.
 * @returns The text, which is also the name of the question.
 */
export const wholeQuestion = (question: string, language: Language = "en"): string =>
  `${question} ${leavesResumes[language]}`;

/**
 * A stored item as the cases need it.
 */
interface TestItem {
  readonly id: string;
  readonly version: number;
}

const listChangedText =
  "This list was changed in another tab or on another device. It is now shown as it is saved. " +
  "Move the item again if you still want to.";

const button = (name: string): Locator => page.getByRole("button", { name, exact: true });

const moveButtons = page.getByRole("button", { name: /^Move (?:up|down) /u });

const alert = page.getByRole("alert");

const questionOn = <Item extends TestItem>({ questionOf }: ListSection<Item>, { name }: NamedItem<Item>): Locator =>
  page.getByRole("group", { name: wholeQuestion(questionOf(name)), exact: true });

/**
 * Renders the page of a list for a signed-in user and waits for its add button.
 *
 * @returns The query client, the element of the page, and the readers of the names of the items in the order of the
 * page and of the announcement region.
 */
const renderSection = async <Item extends TestItem>(
  section: ListSection<Item>,
  items: readonly NamedItem<Item>[],
  calls: Partial<Record<LibraryOperationName, LibraryCallAnswer>> = {},
) => {
  await applyAccountMock({ session: "signed-in" });
  await applyLibraryMock({ library: section.libraryWith(items.map(({ item }) => item)), calls });
  const { screen, queryClient } = await renderScreen(section.page, { path: "/library" });
  await expect.element(button(section.addName)).toBeVisible();
  const placeOf = ({ name }: NamedItem<Item>) =>
    button(`Edit ${name}`)
      .elements()
      .map((element) => ({ name, top: element.getBoundingClientRect().top }));

  return {
    queryClient,
    container: screen.container,
    namesNow: () =>
      section.items
        .flatMap(placeOf)
        .toSorted((one, other) => one.top - other.top)
        .map(({ name }) => name),
    announced: () => screen.container.querySelector("[role='status']")?.textContent,
  };
};

/**
 * Renders the three items and moves the first one down. The server holds the order until the test lets it go.
 *
 * @param answer - What the order call answers once it is released.
 * @returns What {@link renderSection} gives.
 */
const startMove = async <Item extends TestItem>(section: ListSection<Item>, answer: LibraryCallAnswer = "loading") => {
  const [first, second, third] = section.items;
  const rendered = await renderSection(section, section.items, { [section.order]: answer });
  await button(`Move down ${first.name}`).click();
  await expect.poll(rendered.namesNow).toEqual([second.name, first.name, third.name]);
  await expect.poll(sentLibraryRequests).toHaveLength(1);

  return rendered;
};

/**
 * For component tests only. Writes down what the page shows after each of its changes: the names of the items of a
 * list, and how many alerts stand, such as "Phone,E-mail 1". So a test sees whether the two came in one step.
 *
 * @param namesNow - Reads the names in the order of the page.
 * @returns The steps, which grow until the test ends.
 */
export const watchSteps = (namesNow: () => readonly unknown[]): readonly string[] => {
  const steps: string[] = [];
  const observer = new MutationObserver(() => {
    steps.push(`${namesNow().join()} ${String(alert.elements().length)}`);
  });
  observer.observe(document.body, { childList: true, subtree: true });
  onTestFinished(() => {
    observer.disconnect();
  });
  return steps;
};

const listCases = <Item extends TestItem>(section: ListSection<Item>): void => {
  const [first, second, third] = section.items;

  test(`${section.name}: the items stand in the order of the answer`, async () => {
    const { namesNow } = await renderSection(section, [third, first, second]);

    expect(namesNow()).toEqual([third.name, first.name, second.name]);
  });

  test(`${section.name}: the only item has no move buttons, and can be deleted`, async () => {
    const { namesNow, announced } = await renderSection(section, [first]);
    expect(namesNow()).toEqual([first.name]);
    expect(moveButtons.elements()).toEqual([]);

    await button(`Delete ${first.name}`).click();
    await button(section.confirmText).click();

    await expect.element(section.heading).toHaveFocus();
    await expect.poll(announced).toBe("Deleted.");
    expect(namesNow()).toEqual([]);
  });

  test(`${section.name}: a name with markup signs is shown as it was typed`, async () => {
    expect(third.name).toContain("<b>");
    const { container } = await renderSection(section, [first, third]);

    await button(`Delete ${third.name}`).click();

    await expect.element(questionOn(section, third)).toHaveFocus();
    expect(container.textContent).toContain("<b>");
    expect(container.querySelector("b")).toBeNull();
  });
};

const moveCases = <Item extends TestItem>(section: ListSection<Item>): void => {
  const [first, second, third] = section.items;

  test(`${section.name}: a move shows the new order at once, sends it, and then follows the library`, async () => {
    const { queryClient, namesNow, announced } = await startMove(section);

    expect(sentLibraryRequests()).toEqual([
      {
        operation: section.order,
        id: section.ownerId,
        body: { ids: [second.item.id, first.item.id, third.item.id] },
      },
    ]);
    releaseHeldLibraryRequests();

    await expect.element(button(`Move down ${first.name}`)).toHaveAttribute("aria-disabled", "false");
    expect(namesNow()).toEqual([second.name, first.name, third.name]);
    await expect.element(alert).not.toBeInTheDocument();
    await expect.poll(announced).toBe(section.movedText(2, 3));
    await applyLibraryMock({ library: section.libraryWith([third.item, second.item, first.item]) });
    await queryClient.refetchQueries();
    await expect.poll(namesNow).toEqual([third.name, second.name, first.name]);
  });

  test(`${section.name}: a move lets the move buttons of this list wait and nothing else`, async () => {
    await startMove(section);

    await expect.poll(() => moveButtons.elements()).toHaveLength(6);
    const waiting = moveButtons.elements().map((element) => element.getAttribute("aria-disabled"));
    await button(`Move up ${third.name}`).click({ force: true });

    expect(waiting).toEqual(Array.from({ length: 6 }, () => "true"));
    await expect.element(button(`Edit ${first.name}`)).toHaveAttribute("aria-disabled", "false");
    await expect.element(button(section.addName)).toHaveAttribute("aria-disabled", "false");
    await waitForArrival();
    expect(sentLibraryRequests()).toHaveLength(1);
  });

  test(`${section.name}: a move keeps focus on the pressed button, also when it has become unavailable`, async () => {
    const { announced } = await renderSection(section, [second, third, first]);
    const moveUp = button(`Move up ${first.name}`);

    await moveUp.click();
    await expect.poll(announced).toBe(section.movedText(2, 3));
    await expect.element(moveUp).toHaveFocus();
    await userEvent.keyboard("{Enter}");
    await expect.poll(announced).toBe(section.movedText(1, 3));

    await expect.element(moveUp).toHaveFocus();
    await expect.element(moveUp).toHaveAttribute("aria-disabled", "true");
    await userEvent.keyboard("{Enter}");
    await waitForArrival();
    expect(sentLibraryRequests()).toHaveLength(2);
  });
};

const refusedMoveCases = <Item extends TestItem>(section: ListSection<Item>): void => {
  const [first, , third] = section.items;

  test.for(["OrderChanged", "NotFound"] as const)(
    `${section.name}: a move refused with %s shows the stored order and says that the list changed`,
    async (answer) => {
      const { namesNow, announced } = await startMove(section, { late: answer });
      await applyLibraryMock({ library: section.libraryWith([third.item, first.item]) });
      const steps = watchSteps(namesNow);

      releaseHeldLibraryRequests();

      await expect.element(alert).toHaveTextContent(listChangedText);
      expect(new Set(steps)).toEqual(new Set([`${third.name},${first.name} 1`]));
      const moved = button(`Edit ${first.name}`).element().closest("li, [role='group']");
      expect(moved?.contains(alert.element())).toBe(true);
      await expect.element(button(`Move down ${first.name}`)).toHaveFocus();
      expect(announced()).toBe("");
    },
  );

  test.for(["OrderChanged", "NotFound"] as const)(
    `${section.name}: a move refused with %s of an item that is gone says so under the heading, which gets focus`,
    async (answer) => {
      const { namesNow } = await startMove(section, { late: answer });
      await applyLibraryMock({ library: section.libraryWith([third.item]) });

      releaseHeldLibraryRequests();

      await expect.element(alert).toHaveTextContent(listChangedText);
      expect(namesNow()).toEqual([third.name]);
      const [upper, lower] = [section.heading, alert].map((part) => part.element().getBoundingClientRect());
      expect(Math.round((lower?.top ?? 0) - (upper?.bottom ?? 0))).toBe(16);
      await expect.element(section.heading).toHaveFocus();
      expect(moveButtons.elements()).toEqual([]);
    },
  );
};

/**
 * The keyboard presses the red button that fails, because its focus is a point of the case. Safari gives a button that
 * is pressed with the pointer no focus. Nothing is lost by that: the next Tab goes on from the pressed button.
 */
const deleteCases = <Item extends TestItem>(section: ListSection<Item>): void => {
  const [first, second] = section.items;
  const question = questionOn(section, first);
  const confirm = button(section.confirmText);
  const sent = { operation: section.remove, id: first.item.id, version: first.item.version };

  test(`${section.name}: a delete is asked for, sent once and announced, and focus goes to the heading`, async () => {
    const { namesNow, announced } = await renderSection(section, [first, second]);

    await button(`Delete ${first.name}`).click();
    await expect.element(question).toHaveFocus();
    expect(sentLibraryRequests()).toEqual([]);
    await confirm.click();

    await expect.element(section.heading).toHaveFocus();
    await expect.poll(announced).toBe("Deleted.");
    expect(namesNow()).toEqual([second.name]);
    expect(sentLibraryRequests()).toEqual([sent]);
  });

  test(`${section.name}: a delete that fails keeps the question, and the red button tries again`, async () => {
    const { namesNow, announced } = await renderSection(section, [first, second], { [section.remove]: "failed" });
    await button(`Delete ${first.name}`).click();
    await expect.element(question).toHaveFocus();

    await userEvent.keyboard("{Tab}{Enter}");

    await expect.element(question.getByRole("alert")).toHaveTextContent("The server failed to answer. Try again.");
    await expect.element(confirm).toHaveFocus();
    expect(namesNow()).toEqual([first.name, second.name]);
    await applyLibraryMock({ calls: { [section.remove]: "ok" } });
    await confirm.click();

    await expect.element(section.heading).toHaveFocus();
    await expect.poll(announced).toBe("Deleted.");
    expect(sentLibraryRequests()).toEqual([sent, sent]);
  });
};

/**
 * For component tests only. The cases every list of the library passes, whatever its items are: their order, a move and
 * its words, a move that is refused, a delete with its question, and a delete that fails. The test file of a kind calls
 * it once, at its top level.
 *
 * @typeParam Item - A stored item.
 * @param section - The list, and what it can say.
 */
export const sectionCases = <Item extends TestItem>(section: ListSection<Item>): void => {
  listCases(section);
  moveCases(section);
  refusedMoveCases(section);
  deleteCases(section);
};
