import type { ApiFieldError } from "./errors";
import type { TextRunRequestDto } from "./generated/model/text-run-request-dto.zod";

/**
 * The bounds of the server the mock keeps. They are copies of the constants of `LibraryLimits`, `FormattedText`,
 * `LinkAddress` and `PartialDate` in the backend project `ResumeConstructor.Core.Domain`.
 */
export const mockLimits = {
  /** The greatest length of a name, a company, a title, a location and a label. */
  name: 200,

  /** The greatest length of the description of a job. */
  description: 300,

  /** The greatest length of a phone number. */
  phone: 50,

  /** The greatest length of a link address. */
  link: 1000,

  /** The greatest length of a formatted text without its link addresses. */
  text: 2000,

  /** The greatest number of parts of a formatted text. */
  runs: 80,

  /** The greatest length of a formatted text together with its link addresses. */
  characters: 4000,

  /** The greatest number of items in one list. */
  itemsInList: 200,

  /** The greatest number of items in one library. */
  itemsInLibrary: 2000,
} as const;

/**
 * A value of a request: a text, or nothing.
 */
type Typed = string | null | undefined;

/**
 * Reads the values of a request as the server does, and writes down each rule a value breaks.
 */
export interface ValueReader {
  /** Reads a line that must be there. The blanks at its ends go away, and each blank inside becomes one space. */
  readonly line: (field: string, value: Typed, limit?: number) => string;

  /** Reads a line that may be missing. An empty one is none. */
  readonly optionalLine: (field: string, value: Typed, limit?: number) => string | null;

  /** Reads two dates that may be missing, of which the second one may not be before the first one. */
  readonly dates: (
    fields: readonly [string, string],
    start: Typed,
    end: Typed,
  ) => readonly [string | null, string | null];

  /** Reads a formatted text that must be there. */
  readonly text: (runs: TextRunRequestDto[] | null | undefined) => TextRunRequestDto[];

  /** Reads a formatted text that may be missing. An empty one is none. */
  readonly optionalText: (runs: TextRunRequestDto[] | null | undefined) => TextRunRequestDto[] | null;

  /** Writes down a broken rule. */
  readonly refuse: (field: string, code: ApiFieldError["code"], limit?: number) => void;

  /** Gives a reader of the values of an item inside this request, whose fields begin with the name of its member. */
  readonly inside: (member: string) => ValueReader;
}

const cleaned = (value: Typed): string => (value ?? "").replaceAll(/\s+/gu, " ").trim();

const isDate = (value: string): boolean =>
  /^\d{4}(?:-(?:0[1-9]|1[0-2]))?$/u.test(value) && value >= "1900" && value < "2101";

/**
 * Tells whether a date lies before another one. Two dates of one year are compared only when both have a month.
 */
const isBefore = (date: string, other: string): boolean => {
  const length = Math.min(date.length, other.length);
  return date.slice(0, length) < other.slice(0, length);
};

/**
 * Finds the first rule a formatted text breaks, in the order of the server.
 *
 * @param runs - The parts of the text.
 * @returns The rule as an error of the field; nothing for a text that keeps every rule.
 */
const problemOf = (runs: readonly TextRunRequestDto[]): ApiFieldError | undefined => {
  const { length } = cleaned(runs.map(({ text }) => text).join(""));
  const links = runs.map(({ link }) => link ?? "");
  const addresses = links.join("").length;
  const rules: readonly (readonly [boolean, ApiFieldError])[] = [
    [length === 0, { field: "runs", code: "Required" }],
    [length > mockLimits.text, { field: "runs", code: "TooLong", limit: mockLimits.text }],
    [runs.length > mockLimits.runs, { field: "runs", code: "TooLong", limit: mockLimits.runs }],
    [
      links.some((link) => link.length > mockLimits.link),
      { field: "runs.link", code: "TooLong", limit: mockLimits.link },
    ],
    [length + addresses > mockLimits.characters, { field: "runs", code: "TooLong", limit: mockLimits.characters }],
  ];
  return rules.find(([isBroken]) => isBroken)?.[1];
};

/**
 * Makes a reader of the values of one request.
 *
 * @param errors - Takes the errors of the fields, in the order the values are read.
 * @param parent - What the name of each field begins with.
 * @returns The reader.
 */
const readerOf = (errors: ApiFieldError[], parent = ""): ValueReader => {
  const refuse: ValueReader["refuse"] = (field, code, limit) => {
    errors.push({ field: parent + field, code, ...(limit === undefined ? {} : { limit }) });
  };
  const optionalLine: ValueReader["optionalLine"] = (field, value, limit = mockLimits.name) => {
    const line = cleaned(value);
    if (line.length > limit) {
      refuse(field, "TooLong", limit);
    }
    return line === "" ? null : line;
  };
  const date = (field: string, value: Typed): string | null => {
    if (cleaned(value) !== "" && !isDate(value ?? "")) {
      refuse(field, "Invalid");
    }
    return cleaned(value) === "" ? null : (value ?? null);
  };
  const textOf = (runs: TextRunRequestDto[] | null | undefined, isRequired: boolean): TextRunRequestDto[] | null => {
    const problem = problemOf(runs ?? []);
    const isMissing = problem?.code === "Required";
    if (problem !== undefined && (isRequired || !isMissing)) {
      refuse(problem.field, problem.code, problem.limit);
    }
    return isMissing ? null : (runs ?? null);
  };

  return {
    refuse,
    optionalLine,
    line: (field, value, limit) => {
      const line = optionalLine(field, value, limit);
      if (line === null) {
        refuse(field, "Required");
      }
      return line ?? "";
    },
    dates: ([startField, endField], start, end) => {
      const [first, last] = [date(startField, start), date(endField, end)];
      if (first !== null && last !== null && isDate(first) && isDate(last) && isBefore(last, first)) {
        refuse(endField, "Invalid");
      }
      return [first, last];
    },
    text: (runs) => textOf(runs, true) ?? [],
    optionalText: (runs) => textOf(runs, false),
    inside: (member) => readerOf(errors, `${parent}${member}.`),
  };
};

/**
 * Makes an item from the values of a request.
 *
 * @typeParam Item - The item.
 * @param make - Reads the values and makes the item.
 * @returns The item, or the errors of the fields when a value breaks a rule.
 */
export const readItem = <Item>(
  make: (read: ValueReader) => Item,
): { readonly item: Item } | { readonly refusal: readonly ApiFieldError[] } => {
  const errors: ApiFieldError[] = [];
  const item = make(readerOf(errors));
  return errors.length > 0 ? { refusal: errors } : { item };
};
