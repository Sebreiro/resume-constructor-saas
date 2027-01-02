import { useRef } from "react";
import type { RefObject } from "react";
import { expect, onTestFinished, test, vi } from "vitest";
import { page, userEvent } from "vitest/browser";
import { useAddContact, useEditContact } from "@/api";
import type { ContactResponseDto, TextRunRequestDto, TextRunResponseDto } from "@/api";
import { boldRun, plainRun } from "@/shared/formatted-text";
import { waitForArrival } from "@/shared/testing";
import { TextField } from "@/shared/ui";
import { checkOptionalText, checkRequiredText } from "./field-rules";
import { formattedTexts, lineTexts, useFieldErrorText } from "./field-texts";
import type { ItemFields, ItemKind } from "./item-kind";
import { KindForm } from "./kind-form";
import styles from "./library-fields.module.css";
import { libraryKinds } from "./library-kinds";
import { button, LibraryTestPage, renderWithLibrary } from "./library-test-page";
import { isSameText, textFields, TextPart, textValuesOf, toTextRequest, useTextPart } from "./text-part";
import type { TextPartField, TextValues } from "./text-part";

/**
 * What the form of a test holds: a text and a name line.
 */
interface NamedText extends TextValues {
  readonly name: string;
}

/**
 * What a form of a test is made of.
 */
interface NamedTextForm {
  /** Whether the text is the first field and has to be there; else it is the last one and may be missing. */
  readonly isTextFirst: boolean;

  /** The text the form starts with; none when absent. */
  readonly stored?: readonly TextRunResponseDto[];
}

const email = { type: "Email", value: "ada@example.test" } as const;

const useNamedText = (isTextFirst: boolean): ItemFields<NamedText, "name" | TextPartField> => {
  const nameRef: RefObject<HTMLInputElement | null> = useRef(null);
  const { inputs, handleRef, settle, enter } = useTextPart();

  return {
    inputs: { name: nameRef, ...inputs },
    settle,
    ...(isTextFirst && { enter }),
    draw: (state, save) => {
      const text = <TextPart {...state} inputs={inputs} handleRef={handleRef} label="Words" onEnter={save} />;
      return (
        <div className={styles["fields"]}>
          {isTextFirst ? text : null}
          <TextField
            ref={nameRef}
            label="Name"
            value={state.values.name}
            {...state.lineOf("name")}
            onChange={({ target }) => {
              state.onChange({ name: target.value }, ["name"]);
            }}
          />
          {isTextFirst ? null : text}
        </div>
      );
    },
  };
};

/**
 * Makes a kind of item with a name line and a text. Its save stores a contact, and the test reads what was sent.
 */
const kindOf = (
  { isTextFirst, stored }: NamedTextForm,
  onSent: (text: readonly TextRunRequestDto[] | undefined) => void,
): ItemKind<ContactResponseDto, NamedText, "name" | TextPartField> => ({
  place: libraryKinds.contact,
  fields: isTextFirst ? [...textFields, "name"] : ["name", ...textFields],
  newTitle: "contacts.new",
  editTitle: "contacts.edit",
  isHeaded: false,
  isWide: true,
  valuesOf: () => ({ name: "", ...textValuesOf(stored) }),
  isSame: () => false,
  requestOf: toTextRequest,
  check: ({ runs }) => (isTextFirst ? checkRequiredText(runs) : checkOptionalText(runs)),
  savedText: () => null,
  useErrorText: () =>
    useFieldErrorText({ name: lineTexts(), ...formattedTexts(isTextFirst ? "summaryRequired" : undefined) }),
  useFields: () => useNamedText(isTextFirst),
  useCalls: () => {
    const [addContact, editContact] = [useAddContact(), useEditContact()];
    return {
      add: (values, libraryId) => {
        onSent(toTextRequest(values));
        return addContact({ data: { libraryId, ...email } });
      },
      edit: (_values, { id, version }) => editContact({ contactId: id, data: { version, ...email } }),
    };
  },
});

const area = page.getByRole("textbox", { name: "Words", exact: true });

const nameField = page.getByLabelText("Name", { exact: true });

const linkField = page.getByRole("textbox", { name: "Link address", exact: true });

const save = button("Save");

/**
 * Renders the open form of a new item.
 *
 * @returns The spy on the text of each request.
 */
const renderForm = async (form: NamedTextForm) => {
  const onSent = vi.fn<(text: readonly TextRunRequestDto[] | undefined) => void>();
  const kind = kindOf(form, onSent);
  await renderWithLibrary(
    <LibraryTestPage>
      {(shown) => <KindForm page={shown} part={{ spot: "add", kind: "contact" }} kind={kind} />}
    </LibraryTestPage>,
    {},
  );
  await expect.element(area).toBeVisible();
  return onSent;
};

const address = "https://example.test/work";

/**
 * Selects the last word of the text, four characters long, and types an address for it.
 */
const typeLink = async (link: string): Promise<void> => {
  await area.click();
  await userEvent.keyboard(`{End}{Shift>}${"{ArrowLeft}".repeat(4)}{/Shift}`);
  await button("Link").click();
  await linkField.fill(link);
};

const ledATeam = [{ text: "Led a team", bold: false }];

test.for(["", "   "])("a text that may be missing and holds “%s” passes and is not sent", async (typed) => {
  const onSent = await renderForm({ isTextFirst: false });
  await area.click();
  await userEvent.keyboard(typed === "" ? "{Shift}" : typed);

  await save.click();

  await expect.poll(() => onSent.mock.calls).toEqual([[undefined]]);
});

test("a text that has to be there says the text of its table, and takes focus", async () => {
  const onSent = await renderForm({ isTextFirst: true });

  await save.click();

  await expect.element(area).toHaveAccessibleDescription(/^Enter the text of the summary\./u);
  await expect.element(area).toHaveFocus();
  expect(onSent).not.toHaveBeenCalled();
  await userEvent.keyboard("W");
  await expect.element(page.getByText("Enter the text of the summary.")).not.toBeInTheDocument();
});

test("a typed address is set before the check of a form with other fields", async () => {
  const onSent = await renderForm({ isTextFirst: false, stored: ledATeam });
  await typeLink("example.test/work");
  await nameField.fill("Ada");

  await save.click();

  await expect
    .poll(() => onSent.mock.calls)
    .toEqual([
      [
        [
          { text: "Led a ", bold: false },
          { text: "team", bold: false, link: address },
        ],
      ],
    ]);
});

test("a wrong address stops the save and takes focus from the other field", async () => {
  const onSent = await renderForm({ isTextFirst: false, stored: ledATeam });
  await typeLink("javascript:alert(1)");
  await nameField.fill("Ada");

  await userEvent.keyboard("{Enter}");

  await expect.element(linkField).toHaveFocus();
  await expect.element(linkField).toHaveAccessibleDescription(/^Enter a web address or an e-mail link/u);
  await waitForArrival();
  expect(onSent).not.toHaveBeenCalled();
});

test("Enter in the text saves", async () => {
  const onSent = await renderForm({ isTextFirst: false });
  await area.click();

  await userEvent.keyboard("Led{Enter}");

  await expect.poll(() => onSent.mock.calls).toEqual([[[{ text: "Led", bold: false }]]]);
});

test("the text is as wide as the form and the other fields keep their width", async () => {
  onTestFinished(() => page.viewport(414, 896));
  await page.viewport(800, 800);
  await renderForm({ isTextFirst: false });
  const widthOf = (element: Element | null | undefined) => element?.getBoundingClientRect().width;

  const form = nameField.element().closest("form");
  expect([widthOf(form), widthOf(nameField.element())]).toEqual([560, 400]);
  expect(widthOf(area.element().closest("[class*='area']:not([role])"))).toBe(560);
});

test("a form that starts with the text opens with its cursor at the end and in the window", async () => {
  onTestFinished(() => page.viewport(414, 896));
  await page.viewport(327, 300);
  await renderForm({ isTextFirst: true, stored: [{ text: "a ".repeat(999).concat("b."), bold: false }] });

  await expect.element(area).toHaveFocus();
  const selection = document.getSelection();
  const { top, bottom } = selection?.getRangeAt(0).getClientRects()[0] ?? new DOMRect(0, -1);
  expect(selection?.anchorOffset).toBe(2000);
  expect([top >= 0, bottom <= window.innerHeight]).toEqual([true, true]);
});

test("a form that starts with another field puts focus there", async () => {
  await renderForm({ isTextFirst: false, stored: ledATeam });

  await expect.element(nameField).toHaveFocus();
});

test("a stored text comes back as the same request", () => {
  const runs = [
    { text: "Led ", bold: false },
    { text: "a team", bold: true, link: address },
  ];

  expect(toTextRequest(textValuesOf(runs))).toStrictEqual(runs);
  expect([null, undefined, []].map((stored) => toTextRequest(textValuesOf(stored)))).toEqual([
    undefined,
    undefined,
    undefined,
  ]);
});

test("two texts are the same by their look, and a typed address is a difference", () => {
  const stored = { runs: [plainRun("Led a team")], isLinkTyped: false };

  expect(isSameText({ runs: [plainRun(" Led  a team ")], isLinkTyped: false }, stored)).toBe(true);
  expect(isSameText({ runs: [boldRun("Led a team")], isLinkTyped: false }, stored)).toBe(false);
  expect(isSameText({ ...stored, isLinkTyped: true }, stored)).toBe(false);
});
