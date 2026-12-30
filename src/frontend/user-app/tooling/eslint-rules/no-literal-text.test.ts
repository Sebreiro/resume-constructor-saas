import { RuleTester } from "@typescript-eslint/rule-tester";
import type { InvalidTestCase, ValidTestCase } from "@typescript-eslint/rule-tester";
import { afterAll, test } from "vitest";
import { noLiteralText } from "./no-literal-text.ts";

RuleTester.afterAll = afterAll;
RuleTester.describe = (_text, callback) => {
  callback();
};
RuleTester.it = (_text, callback) => {
  callback();
};

type MessageId = "literalAttribute" | "literalChild" | "literalText";

const ruleTester = new RuleTester({ languageOptions: { parserOptions: { ecmaFeatures: { jsx: true } } } });

const filename = "no-literal-text-sample.tsx";

const run = (valid: readonly string[], invalid: readonly InvalidTestCase<MessageId, []>[]): void => {
  const validCases: ValidTestCase<[]>[] = valid.map((code) => ({ code, filename }));
  ruleTester.run("no-literal-text", noLiteralText, {
    valid: validCases,
    invalid: invalid.map((item) => ({ ...item, filename })),
  });
};

const textAttributes = [
  "aria-label",
  "aria-description",
  "aria-placeholder",
  "aria-roledescription",
  "aria-valuetext",
  "title",
  "alt",
  "placeholder",
  "label",
];

const otherAttributes = ["className", "id", "type", "role", "lang", "data-tone"];

const reportedOnce = (messageId: "literalChild" | "literalText"): InvalidTestCase<MessageId, []>["errors"] => [
  { messageId },
];

const reportedAttribute = (name: string): InvalidTestCase<MessageId, []>["errors"] => [
  { messageId: "literalAttribute", data: { name } },
];

test("JSX text that holds a letter is reported", () => {
  run(
    [],
    [
      { code: "export const Title = () => <h1>My resumes</h1>;", errors: reportedOnce("literalText") },
      { code: "export const Title = () => <>Mis currículums</>;", errors: reportedOnce("literalText") },
      { code: "export const Count = () => <p>\n  3 resumes\n</p>;", errors: reportedOnce("literalText") },
    ],
  );
});

test("a string literal used as a JSX child is reported", () => {
  run(
    [],
    [
      { code: 'export const Title = () => <h1>{"My resumes"}</h1>;', errors: reportedOnce("literalChild") },
      { code: "export const Title = () => <>{'My resumes'}</>;", errors: reportedOnce("literalChild") },
    ],
  );
});

test("a template literal used as a JSX child is reported", () => {
  run(
    [],
    [
      { code: "export const Title = () => <h1>{`My resumes`}</h1>;", errors: reportedOnce("literalChild") },
      {
        code: "export const Count = ({ count }: { count: number }) => <p>{`${String(count)} resumes`}</p>;",
        errors: reportedOnce("literalChild"),
      },
    ],
  );
});

test("a string literal as the value of a text attribute is reported, with or without braces", () => {
  run(
    [],
    textAttributes.flatMap((name) => [
      { code: `export const Field = () => <input ${name}="Your name" />;`, errors: reportedAttribute(name) },
      { code: `export const Field = () => <input ${name}={"Your name"} />;`, errors: reportedAttribute(name) },
    ]),
  );
});

test("a template literal as the value of a text attribute is reported", () => {
  run(
    [],
    [
      {
        code: "export const Field = () => <input aria-label={`Your name`} />;",
        errors: reportedAttribute("aria-label"),
      },
    ],
  );
});

test("a call of the translation function as a child or as an attribute value passes", () => {
  run(
    [
      'export const Title = ({ t }: { t: (key: string) => string }) => <h1>{t("title")}</h1>;',
      'export const Field = ({ t }: { t: (key: string) => string }) => <input aria-label={t("name")} />;',
      'export const Field = ({ t }: { t: (key: string) => string }) => <img alt={t("photo")} title={t("photo")} />;',
    ],
    [],
  );
});

test("JSX text made of spaces, digits or punctuation only passes", () => {
  run(
    [
      "export const Row = ({ first, second }: { first: string; second: string }) => <p>{first} {second}</p>;",
      "export const Row = ({ first, second }: { first: string; second: string }) => <p>{first}: {second}.</p>;",
      "export const Row = ({ count }: { count: number }) => <p>\n  {count} / 10 (100%)\n</p>;",
      "export const Row = ({ first, last }: { first: string; last: string }) => <p>{first}&nbsp;&#8212; {last}</p>;",
    ],
    [],
  );
});

test("a string or template literal child with no letter passes", () => {
  run(
    [
      'export const Row = ({ first, second }: { first: string; second: string }) => <p>{first}{" "}{second}</p>;',
      "export const Row = ({ done, all }: { done: string; all: string }) => <p>{`${done} / ${all} (100%)`}</p>;",
      "export const Row = ({ first, last }: { first: string; last: string }) => <pre>{`${first}\\n${last}`}</pre>;",
    ],
    [],
  );
});

test("a string value of an attribute that holds no screen text passes", () => {
  run(
    [
      ...otherAttributes.map((name) => `export const Field = () => <input ${name}="primary" />;`),
      ...otherAttributes.map((name) => `export const Field = () => <input ${name}={"primary"} />;`),
      'export const Field = () => <input aria-label="" title="1 / 2" />;',
    ],
    [],
  );
});

test("an identifier or a member expression as a child or as an attribute value passes", () => {
  run(
    [
      "export const Title = ({ title }: { title: string }) => <h1>{title}</h1>;",
      "export const Title = ({ texts }: { texts: { title: string } }) => <h1>{texts.title}</h1>;",
      "export const Field = ({ texts }: { texts: { name: string } }) => <input aria-label={texts.name} />;",
      "export const Field = ({ name }: { name: string }) => <input placeholder={name} />;",
    ],
    [],
  );
});

test("a string literal outside JSX, or inside an expression of a child, is not screen text for the rule", () => {
  run(
    [
      'export const title = "My resumes";',
      'export const Title = ({ isMine }: { isMine: boolean }) => <h1>{isMine ? "My resumes" : "Resumes"}</h1>;',
    ],
    [],
  );
});
