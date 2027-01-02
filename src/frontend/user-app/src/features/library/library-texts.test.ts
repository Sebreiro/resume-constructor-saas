import { expect, test } from "vitest";
import { renderHook } from "vitest-browser-react";
import { FieldErrorCode, ProblemCode } from "@/api";
import type { RequestDisplayState } from "@/api";
import { toFormProblem } from "@/shared/forms";
import type { FieldError } from "@/shared/forms";
import { I18nProvider, languages, setLanguage } from "@/shared/i18n";
import { contactKinds, contactValueKinds } from "@/shared/library-view";
import type { ContactKind } from "@/shared/library-view";
import { formattedTexts, lineTexts, useFieldErrorText } from "./field-texts";
import type { FieldTexts } from "./field-texts";
import {
  bulletFields,
  contactFields,
  jobFields,
  newJobFields,
  newJobFormValues,
  profileFields,
  roleFields,
  roleFormValues,
} from "./item-values";
import {
  bulletTexts,
  contactTexts,
  jobTexts,
  newJobTexts,
  profileTexts,
  roleTexts,
  useLibraryTexts,
} from "./library-texts";

const unknownText = "This value is not accepted.";

const characterText = "This text holds a character that cannot be saved. Delete the text and type it again.";

const mixedText = "This text has too many bold parts and links. Use fewer of them.";

const emailText = "Enter a valid e-mail address, such as name@example.com.";

const atMost = (length: string): string => `This can have ${length} characters at most.`;

/**
 * A code the app's copy of the contract does not hold, as a later server could send it.
 */
const laterCode = "Reserved" as FieldErrorCode;

/**
 * Runs the hook of a form with its table.
 */
const renderErrorText = async <Field extends string, Values>(table: FieldTexts<Field, Values>) => {
  const { result } = await renderHook(() => useFieldErrorText(table), { wrapper: I18nProvider });
  return (...args: Parameters<typeof result.current>): string => result.current(...args);
};

/**
 * A field of a table, and how a form renders the texts of it for what the form holds.
 */
const caseOf = <Field extends string, Values>(table: FieldTexts<Field, Values>, field: Field, values: Values) => ({
  field,
  values,
  render: async () => {
    const textOf = await renderErrorText(table);
    return (error: FieldError): string => textOf(field, error, values);
  },
});

const endYears = ["", "2021"];

/**
 * Every field of every table with what its text depends on: the kind of a contact, and the year of an end.
 */
const fieldCases = [
  ...profileFields.map((field) => caseOf(profileTexts, field, {})),
  ...contactFields.flatMap((field) => contactKinds.map((type) => caseOf(contactTexts, field, { type }))),
  ...jobFields.map((field) => caseOf(jobTexts, field, {})),
  ...roleFields.flatMap((field) =>
    endYears.map((endYear) => caseOf(roleTexts, field, { ...roleFormValues(), endYear })),
  ),
  ...newJobFields.flatMap((field) =>
    endYears.map((endYear) => caseOf(newJobTexts, field, { role: { ...roleFormValues(), endYear } })),
  ),
  ...bulletFields.map((field) => caseOf(bulletTexts, field, {})),
];

/**
 * Runs the hook of the problem texts as a form does.
 */
const renderTexts = () => renderHook(useLibraryTexts, { wrapper: I18nProvider });

/**
 * The text of every code on a field: of an empty value, a value that is too long with the limit of the server, and a
 * value that is wrong in another way.
 */
const rowOf = <Field extends string, Values>(
  table: FieldTexts<Field, Values>,
  field: Field,
  values: Values,
  ...[empty, long, wrong]: readonly [string, string, string]
) => [field as string, values as unknown, empty, long, wrong, caseOf(table, field, values).render] as const;

const noRole = roleFormValues();

const noJob = newJobFormValues();

const fieldRows = [
  rowOf(profileTexts, "fullName", {}, "Enter your name.", atMost("200"), characterText),
  rowOf(jobTexts, "company", {}, "Enter the company.", atMost("200"), characterText),
  rowOf(roleTexts, "title", noRole, "Enter the title of the role.", atMost("200"), characterText),
  rowOf(newJobTexts, "role.title", noJob, "Enter the title of the role.", atMost("200"), characterText),
  rowOf(contactTexts, "label", { type: "Other" }, "Enter a label, such as Portfolio.", atMost("200"), characterText),
  rowOf(profileTexts, "location", {}, unknownText, atMost("200"), characterText),
  rowOf(newJobTexts, "role.location", noJob, unknownText, atMost("200"), characterText),
  rowOf(jobTexts, "description", {}, unknownText, atMost("300"), characterText),
  rowOf(roleTexts, "start", noRole, "Enter the year you started.", unknownText, "Enter a year from 1900 to 2100."),
  rowOf(
    newJobTexts,
    "role.start",
    noJob,
    "Enter the year you started.",
    unknownText,
    "Enter a year from 1900 to 2100.",
  ),
  rowOf(bulletTexts, "runs", {}, "Enter the text of the bullet.", atMost("2,000"), characterText),
  rowOf(
    bulletTexts,
    "runs.link",
    {},
    "Enter a link address.",
    atMost("1,000"),
    "Enter a web address or an e-mail link, such as https://example.com or mailto:name@example.com.",
  ),
  rowOf(contactTexts, "type", { type: "Other" }, unknownText, unknownText, unknownText),
];

const endRequired = "Enter the year you finished, or tick “I work here now”.";

const valueTexts = {
  email: ["Enter an e-mail address.", emailText, emailText],
  phone: ["Enter a phone number.", atMost("50"), characterText],
  link: ["Enter a link address.", atMost("1,000"), "Enter a web address, such as https://example.com."],
} as const;

/**
 * The rows of an end, for a year, for a year out of bounds and for no year.
 */
const endRows = (
  [
    [" 2021 ", "The end is before the start. Check both dates."],
    ["1899", "Enter a year from 1900 to 2100."],
    ["", "Enter a year from 1900 to 2100."],
  ] as const
).flatMap(([endYear, wrong]) => {
  const role = { ...noRole, endYear };
  return [
    rowOf(roleTexts, "end", role, endRequired, unknownText, wrong),
    rowOf(newJobTexts, "role.end", { role }, endRequired, unknownText, wrong),
  ];
});

test.for([
  ...fieldRows,
  ...endRows,
  ...contactKinds.map((type) => {
    const [empty, long, wrong] = valueTexts[contactValueKinds[type]];
    return rowOf(contactTexts, "value", { type }, empty, long, wrong);
  }),
])("the field %s with %j shows the texts of the contract", async ([, , empty, long, wrong, render]) => {
  const textOf = await render();

  expect(textOf({ code: "Required" })).toBe(empty);
  expect(textOf({ code: "TooLong" })).toBe(long);
  expect(textOf({ code: "Invalid" })).toBe(wrong);
});

test.for(contactKinds)("says what an e-mail address looks like for an e-mail contact only: %s", async (type) => {
  const textOf = await renderErrorText(contactTexts);

  expect(textOf("value", { code: "InvalidEmail" }, { type })).toBe(
    type === ("Email" satisfies ContactKind) ? emailText : unknownText,
  );
});

test("has a text for every field and every field code of the server, and shows no code", async () => {
  for (const { render } of fieldCases) {
    const textOf = await render();
    for (const language of languages) {
      await setLanguage(language);
      for (const code of [...FieldErrorCode.options, laterCode]) {
        const text = textOf({ code, limit: 7 });

        expect(text).toMatch(/^\p{Lu}.* .*\.$/u);
        expect(text).not.toMatch(/fieldError|\{\{/u);
        expect(text).not.toContain(code);
      }
    }
  }
});

test("a field with no text of its own for a code shows the general text, in the active language", async () => {
  const contactText = await renderErrorText(contactTexts);
  const profileText = await renderErrorText(profileTexts);

  expect(contactText("type", { code: "Invalid" }, { type: "Other" })).toBe(unknownText);
  expect(profileText("fullName", { code: laterCode }, {})).toBe(unknownText);

  await setLanguage("es");

  await expect.poll(() => contactText("type", { code: "Invalid" }, { type: "Other" })).toBe("Este valor no se acepta.");
});

test("a length text has the number of the server, in the format of the language", async () => {
  const profileText = await renderErrorText(profileTexts);
  const textOf = (limit: number): string => profileText("fullName", { code: "TooLong", limit }, {});

  expect(textOf(12_500)).toBe(atMost("12,500"));

  await setLanguage("es");

  await expect.poll(() => textOf(12_500)).toBe("Esto puede tener 12.500 caracteres como máximo.");
});

test.for([
  ["a bullet", bulletTexts],
  ["a formatted text of another kind", formattedTexts()],
] as const)("tells a text that is too long from one that is too mixed: %s", async ([, table]) => {
  const textOf = await renderErrorText(table);

  expect(textOf("runs", { code: "TooLong", limit: 2000 }, {})).toBe(atMost("2,000"));
  expect(textOf("runs", { code: "TooLong", limit: 80 }, {})).toBe(mixedText);
  expect(textOf("runs", { code: "TooLong", limit: 4000 }, {})).toBe(mixedText);
});

test("the same field name has another text in the table of another kind", async () => {
  const roleText = await renderErrorText(roleTexts);
  const otherText = await renderErrorText({ title: lineTexts("itemTitleRequired") });

  expect(roleText("title", { code: "Required" }, noRole)).toBe("Enter the title of the role.");
  expect(otherText("title", { code: "Required" }, {})).toBe("Enter the title.");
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
