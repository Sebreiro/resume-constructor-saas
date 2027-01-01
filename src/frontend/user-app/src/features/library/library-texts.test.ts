import { expect, test } from "vitest";
import { renderHook } from "vitest-browser-react";
import { FieldErrorCode, ProblemCode } from "@/api";
import type { RequestDisplayState } from "@/api";
import { toFormProblem } from "@/shared/forms";
import type { FieldError } from "@/shared/forms";
import { I18nProvider, languages, setLanguage } from "@/shared/i18n";
import {
  bulletFields,
  contactFields,
  contactKinds,
  contactValueKinds,
  jobFields,
  newJobFields,
  profileFields,
  roleFields,
} from "./item-values";
import type { ContactKind } from "./item-values";
import { useLibraryTexts } from "./library-texts";
import type { FieldErrorValues, LibraryField } from "./library-texts";

const unknownText = "This value is not accepted.";

const characterText = "This text holds a character that cannot be saved. Delete the text and type it again.";

const mixedText = "This bullet has too many bold parts and links. Use fewer of them.";

const emailText = "Enter a valid e-mail address, such as name@example.com.";

const atMost = (length: string): string => `This can have ${length} characters at most.`;

/**
 * A code the app's copy of the contract does not hold, as a later server could send it.
 */
const laterCode = "Reserved" as FieldErrorCode;

const fields: readonly LibraryField[] = [
  ...new Set([...profileFields, ...contactFields, ...jobFields, ...roleFields, ...newJobFields, ...bulletFields]),
];

/**
 * Every field with what its text depends on: the kind of a contact, and the year of an end.
 */
const fieldCases = fields.flatMap((field): readonly { field: LibraryField; values: FieldErrorValues }[] => {
  if (field === "value") {
    return contactKinds.map((type) => ({ field, values: { type } }));
  }
  return field === "end" || field === "role.end"
    ? ["", "2021"].map((endYear) => ({ field, values: { endYear } }))
    : [{ field, values: {} }];
});

/**
 * Runs the hook as a form does.
 */
const renderTexts = () => renderHook(useLibraryTexts, { wrapper: I18nProvider });

/**
 * The text of every code on a field: of an empty value, a value that is too long with the limit of the server, and a
 * value that is wrong in another way.
 */
type FieldRow = readonly [LibraryField, FieldErrorValues, string, string, string];

const fieldRows: readonly FieldRow[] = [
  ["fullName", {}, "Enter your name.", atMost("200"), characterText],
  ["company", {}, "Enter the company.", atMost("200"), characterText],
  ["title", {}, "Enter the title of the role.", atMost("200"), characterText],
  ["role.title", {}, "Enter the title of the role.", atMost("200"), characterText],
  ["label", {}, "Enter a label, such as Portfolio.", atMost("200"), characterText],
  ["location", {}, unknownText, atMost("200"), characterText],
  ["role.location", {}, unknownText, atMost("200"), characterText],
  ["description", {}, unknownText, atMost("300"), characterText],
  ["start", {}, "Enter the year you started.", unknownText, "Enter a year from 1900 to 2100."],
  ["role.start", {}, "Enter the year you started.", unknownText, "Enter a year from 1900 to 2100."],
  ["runs", {}, "Enter the text of the bullet.", atMost("2,000"), characterText],
  [
    "runs.link",
    {},
    "Enter a link address.",
    atMost("1,000"),
    "Enter a web address or an e-mail link, such as https://example.com or mailto:name@example.com.",
  ],
  ["type", {}, unknownText, unknownText, unknownText],
];

const endRequired = "Enter the year you finished, or tick “I work here now”.";

const valueTexts = {
  email: ["Enter an e-mail address.", emailText, emailText],
  phone: ["Enter a phone number.", atMost("50"), characterText],
  link: ["Enter a link address.", atMost("1,000"), "Enter a web address, such as https://example.com."],
} as const;

test.for([
  ...fieldRows,
  ...(["end", "role.end"] as const).flatMap((field): readonly FieldRow[] => [
    [field, { endYear: " 2021 " }, endRequired, unknownText, "The end is before the start. Check both dates."],
    [field, { endYear: "1899" }, endRequired, unknownText, "Enter a year from 1900 to 2100."],
    [field, { endYear: "" }, endRequired, unknownText, "Enter a year from 1900 to 2100."],
  ]),
  ...contactKinds.map((type): FieldRow => ["value", { type }, ...valueTexts[contactValueKinds[type]]]),
])("the field %s with %j shows the texts of the contract", async ([field, values, empty, long, wrong]) => {
  const { result: texts } = await renderTexts();
  const textOf = (error: FieldError): string => texts.current.fieldErrorText(field, error, values);

  expect(textOf({ code: "Required" })).toBe(empty);
  expect(textOf({ code: "TooLong" })).toBe(long);
  expect(textOf({ code: "Invalid" })).toBe(wrong);
});

test.for(contactKinds)("says what an e-mail address looks like for an e-mail contact only: %s", async (type) => {
  const { result: texts } = await renderTexts();

  expect(texts.current.fieldErrorText("value", { code: "InvalidEmail" }, { type })).toBe(
    type === ("Email" satisfies ContactKind) ? emailText : unknownText,
  );
});

test("has a text for every field and every field code of the server, and shows no code", async () => {
  const { result: texts } = await renderTexts();

  for (const language of languages) {
    await setLanguage(language);
    for (const { field, values } of fieldCases) {
      for (const code of [...FieldErrorCode.options, laterCode]) {
        const text = texts.current.fieldErrorText(field, { code, limit: 7 }, values);

        expect(text).toMatch(/^\p{Lu}.* .*\.$/u);
        expect(text).not.toMatch(/fieldError|\{\{/u);
        expect(text).not.toContain(code);
      }
    }
  }
});

test("a field with no text of its own for a code shows the general text, in the active language", async () => {
  const { result: texts } = await renderTexts();

  expect(texts.current.fieldErrorText("type", { code: "Invalid" })).toBe(unknownText);
  expect(texts.current.fieldErrorText("fullName", { code: laterCode })).toBe(unknownText);

  await setLanguage("es");

  await expect.poll(() => texts.current.fieldErrorText("type", { code: "Invalid" })).toBe("Este valor no se acepta.");
});

test("a length text has the number of the server, in the format of the language", async () => {
  const { result: texts } = await renderTexts();
  const textOf = (limit: number): string => texts.current.fieldErrorText("fullName", { code: "TooLong", limit });

  expect(textOf(12_500)).toBe(atMost("12,500"));

  await setLanguage("es");

  await expect.poll(() => textOf(12_500)).toBe("Esto puede tener 12.500 caracteres como máximo.");
});

test("tells a bullet that is too long from one that is too mixed", async () => {
  const { result: texts } = await renderTexts();
  const textOf = (error: FieldError): string => texts.current.fieldErrorText("runs", error);

  expect(textOf({ code: "TooLong", limit: 2000 })).toBe(atMost("2,000"));
  expect(textOf({ code: "TooLong", limit: 80 })).toBe(mixedText);
  expect(textOf({ code: "TooLong", limit: 4000 })).toBe(mixedText);
});

/**
 * The codes the library shows with a text of its own. The pages say what `NotFound`, `ItemChanged`, `OrderChanged`
 * and `LastRole` mean, because that depends on what the user did.
 */
const ownCodes: readonly ProblemCode[] = ["RateLimited", "ListFull", "LibraryFull"];

test("has an entry for every problem code of the contract", async () => {
  const { result: texts } = await renderTexts();

  for (const code of ProblemCode.options) {
    expect([code, texts.current.problemText(code) !== undefined]).toEqual([code, ownCodes.includes(code)]);
  }
  expect(texts.current.problemText("RateLimited")).toBe("Too many attempts. Wait a few minutes and try again.");
});

test("gives the full list its two limits in the format of the language", async () => {
  const { result: texts } = await renderTexts();
  const full =
    "There is no room for another item. A list can hold 200 items and the library 2,000. " +
    "Delete something you no longer need first.";

  expect([texts.current.problemText("ListFull"), texts.current.problemText("LibraryFull")]).toEqual([full, full]);

  await setLanguage("es");

  await expect
    .poll(() => texts.current.problemText("ListFull"))
    .toBe(
      "No hay sitio para otro elemento. Una lista puede tener 200 elementos y la biblioteca 2000. " +
        "Elimina primero algo que ya no necesites.",
    );
});

test.for(["NotFound", "ItemChanged", "OrderChanged", "LastRole", "NotSignedIn"] as const)(
  "falls back to the common text for a code without one: %s",
  async (code) => {
    const { result: texts } = await renderTexts();
    const state: RequestDisplayState = { kind: "problem", code, fieldErrors: [], traceId: "00-library-texts-01" };

    expect(toFormProblem(state, { fields: contactFields, problemText: texts.current.problemText })).toEqual({
      text: { namespace: "common", key: "request.failed" },
      traceIdLine: { traceId: "00-library-texts-01" },
    });
  },
);
