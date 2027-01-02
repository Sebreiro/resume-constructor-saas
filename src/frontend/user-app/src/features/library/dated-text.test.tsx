import { expect, test, vi } from "vitest";
import { page, userEvent } from "vitest/browser";
import { render } from "vitest-browser-react";
import { applyLibraryMock, releaseHeldLibraryRequests, sentLibraryRequests, useAddContact } from "@/api";
import type { ContactResponseDto } from "@/api";
import { I18nProvider } from "@/shared/i18n";
import {
  checkDatedText,
  datedTextFields,
  DatedTextFields,
  DatedTextLines,
  datedTextValuesOf,
  isSameDatedText,
  toDatedTextRequest,
  useDatedText,
} from "./dated-text";
import type { DatedTextField, DatedTextRequest, DatedTextValues, StoredDatedText } from "./dated-text";
import { dateRangeTexts, formattedTexts, useFieldErrorText } from "./field-texts";
import type { ItemKind } from "./item-kind";
import { KindForm } from "./kind-form";
import { libraryKinds } from "./library-kinds";
import { button, gapBetween, LibraryTestPage, renderWithLibrary } from "./library-test-page";

const box = "It is still going on";

/**
 * Makes a kind of item with dates and a text alone. Its save stores a contact, and the test reads what was sent.
 */
const datedKind = (
  stored: StoredDatedText,
  onSent: (request: DatedTextRequest) => void,
): ItemKind<ContactResponseDto, DatedTextValues, DatedTextField> => ({
  place: libraryKinds.contact,
  fields: datedTextFields,
  newTitle: "contacts.new",
  editTitle: "contacts.edit",
  isHeaded: false,
  isWide: true,
  valuesOf: () => datedTextValuesOf(stored),
  isSame: (values) => isSameDatedText(values, datedTextValuesOf(stored)),
  requestOf: toDatedTextRequest,
  check: checkDatedText,
  savedText: () => <DatedTextLines item={stored} />,
  useErrorText: () => useFieldErrorText({ ...dateRangeTexts("field.goesOn"), ...formattedTexts() }),
  useFields: () => {
    const { settle, ...elements } = useDatedText();
    return {
      inputs: elements.inputs,
      settle,
      draw: (state, save) => (
        <DatedTextFields {...state} {...elements} boxLabel={box} textLabel="Details" onEnter={save} />
      ),
    };
  },
  useCalls: () => {
    const addContact = useAddContact();
    const add = (values: DatedTextValues, libraryId: string) => {
      onSent(toDatedTextRequest(values));
      return addContact({ data: { libraryId, type: "Email", value: "ada@example.test" } });
    };
    return { add, edit: (values) => add(values, "") };
  },
});

const fieldOf = (label: string) => page.getByLabelText(label, { exact: true });

const [startYear, endYear] = [fieldOf("Start year"), fieldOf("End year")];

const save = button("Save");

const goesOn = page.getByRole("checkbox", { name: box, exact: true });

const area = page.getByRole("textbox", { name: "Details", exact: true });

/**
 * Renders the open form of a new item that starts with stored values.
 *
 * @returns The spy on the members of each request.
 */
const renderForm = async (stored: StoredDatedText = {}) => {
  const onSent = vi.fn<(request: DatedTextRequest) => void>();
  const kind = datedKind(stored, onSent);
  const draw = (shown: Parameters<typeof KindForm>[0]["page"]) => (
    <KindForm page={shown} part={{ spot: "add", kind: "contact" }} kind={kind} />
  );
  await renderWithLibrary(<LibraryTestPage>{draw}</LibraryTestPage>, {});
  await expect.element(startYear).toHaveFocus();
  return onSent;
};

const runs = [
  { text: "Graduated with ", bold: false },
  { text: "honours", bold: true },
];

test.for([
  ["nothing", {}],
  ["a start alone", { start: "2012" }],
  ["an end alone", { end: "2016-06" }],
  ["both dates and a text", { start: "2012-09", end: "2016-06", runs }],
  ["a text alone", { runs }],
] as const)("a stored item with %s comes back as the same request", async ([, stored]) => {
  const item = { ...stored, ...("runs" in stored && { runs: [...stored.runs] }) };
  const onSent = await renderForm(item);

  await save.click();

  await expect.poll(() => onSent.mock.calls).toEqual([[item]]);
  expect(Object.keys(onSent.mock.calls[0]?.[0] ?? {})).toEqual(Object.keys(item));
  expect(isSameDatedText(datedTextValuesOf(item), datedTextValuesOf(item))).toBe(true);
});

test("the text may be missing, so its field is not said to be required", async () => {
  await renderForm();

  await expect.element(area).toBeVisible();
  await expect.element(area).not.toBeRequired();
});

test("a wrong date and a wrong address in the text are told at their own fields", async () => {
  const onSent = await renderForm({ runs: [{ text: "Here", bold: false }] });
  await userEvent.fill(startYear, "2016");
  await userEvent.fill(endYear, "2012");
  await userEvent.click(area);
  await userEvent.keyboard("{ControlOrMeta>}a{/ControlOrMeta}");
  await button("Link").click();
  const address = page.getByRole("textbox", { name: "Link address", exact: true });
  await address.fill("javascript:alert(1)");

  await save.click();

  await expect.element(address).toHaveFocus();
  await expect.element(address).toHaveAccessibleDescription(/^Enter a web address or an e-mail link/u);
  await address.fill("example.test");
  await save.click();

  await expect.element(endYear).toHaveFocus();
  await expect.element(endYear).toHaveAccessibleDescription("The end is before the start. Check both dates.");
  await expect.element(area).not.toHaveAttribute("aria-invalid");
  expect(onSent).not.toHaveBeenCalled();
});

test("the dates, the box and the text can be changed while a save runs", async () => {
  await renderForm({ start: "2012", end: "2016" });
  await applyLibraryMock({ calls: { addContact: "loading" } });
  await save.click();
  await expect.poll(() => sentLibraryRequests().length).toBe(1);
  await expect.element(save).toHaveAttribute("aria-disabled", "true");

  await userEvent.fill(startYear, "2013");
  await userEvent.fill(endYear, "2017");
  await userEvent.selectOptions(fieldOf("Start month"), "March");
  await userEvent.click(area);
  await userEvent.keyboard("More");
  await goesOn.click();

  await expect.element(startYear).toHaveValue("2013");
  await expect.element(area).toHaveTextContent("More");
  await expect.element(endYear).not.toBeInTheDocument();
  await goesOn.click();
  await expect.element(endYear).toHaveValue("2017");
  releaseHeldLibraryRequests();
});

test("any of the values makes the form another one", () => {
  const stored = datedTextValuesOf({ start: "2012", end: "2016", runs });

  expect(isSameDatedText({ ...stored, endYear: "2017" }, stored)).toBe(false);
  expect(isSameDatedText({ ...stored, runs: [] }, stored)).toBe(false);
  expect(isSameDatedText({ ...stored, isLinkTyped: true }, stored)).toBe(false);
});

const linesOf = async (item: StoredDatedText, between?: string) => {
  const line = between === undefined ? undefined : <p style={{ margin: 0 }}>{between}</p>;
  const { container } = await render(<DatedTextLines item={item}>{line}</DatedTextLines>, { wrapper: I18nProvider });
  return Array.from(container.querySelectorAll("p"), ({ textContent }) => textContent);
};

test.for([
  ["nothing", {}, []],
  ["null for everything", { start: null, end: null, runs: null }, []],
  ["an empty text", { end: "2016-06", runs: [] }, ["June 2016"]],
  ["a start alone", { start: "2021" }, ["2021 – present"]],
  ["a text alone", { runs }, ["Graduated with honours"]],
] as const)("the lines of a stored item with %s", async ([, item, expected]) => {
  expect(await linesOf(item)).toEqual(expected);
});

test("the lines of a kind stand between the dates and the text", async () => {
  const lines = await linesOf({ start: "2012", end: "2016-06", runs }, "Lisbon");

  expect(lines).toEqual(["2012 – June 2016", "Lisbon", "Graduated with honours"]);
  await expect.element(page.getByText("honours", { exact: true })).toHaveStyle({ fontWeight: "700" });
  const paragraphs = page.getByRole("paragraph");
  expect(gapBetween(paragraphs.nth(1), paragraphs.nth(2))).toBe(8);
});
