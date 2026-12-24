import { RuleTester } from "@typescript-eslint/rule-tester";
import type { InvalidTestCase, ValidTestCase } from "@typescript-eslint/rule-tester";
import { afterAll, test } from "vitest";
import { noBodyComments } from "./no-body-comments.ts";

RuleTester.afterAll = afterAll;
RuleTester.describe = (_text, callback) => {
  callback();
};
RuleTester.it = (_text, callback) => {
  callback();
};

const ruleTester = new RuleTester({ languageOptions: { parserOptions: { ecmaFeatures: { jsx: true } } } });

const run = (valid: readonly ValidTestCase<[]>[], invalid: readonly InvalidTestCase<"bodyComment", []>[]): void => {
  ruleTester.run("no-body-comments", noBodyComments, { valid, invalid });
};

const commentOn = (...lineNumbers: readonly number[]): InvalidTestCase<"bodyComment", []>["errors"] =>
  lineNumbers.map((line) => ({ messageId: "bodyComment", line }));

test("a line comment inside a function body is reported", () => {
  run([], [{ code: "function one(): number {\n  // the first number\n  return 1;\n}", errors: commentOn(2) }]);
});

test("a block comment inside a method body is reported", () => {
  run(
    [],
    [
      {
        code: "class Sample {\n  one(): number {\n    /* the first number */\n    return 1;\n  }\n}",
        errors: commentOn(3),
      },
    ],
  );
});

test("a JSX comment inside a component body is reported", () => {
  run(
    [],
    [
      {
        code: "function Panel() {\n  return (\n    <div>\n      {/* the panel body */}\n    </div>\n  );\n}",
        errors: commentOn(4),
      },
      { code: "const Panel = () => (\n  <div>\n    {/* the panel body */}\n  </div>\n);", errors: commentOn(3) },
    ],
  );
});

test("a comment inside an arrow expression body is reported", () => {
  run(
    [],
    [
      { code: "const add = (a: number, b: number): number =>\n  // the sum\n  a + b;", errors: commentOn(2) },
      { code: "const add = (a: number, b: number): number => (a /* first */ + b);", errors: commentOn(1) },
    ],
  );
});

test("TSDoc on a function inside another function's body is reported", () => {
  run(
    [],
    [
      {
        code: [
          "function outer(): number {",
          "  /** The inner value. */",
          "  const inner = (): number => 1;",
          "  return inner();",
          "}",
        ].join("\n"),
        errors: commentOn(2),
      },
    ],
  );
});

test("a comment inside nested function bodies is reported once", () => {
  run(
    [],
    [
      {
        code: [
          "function outer(): number {",
          "  const inner = (): number => {",
          "    // inner",
          "    return 1;",
          "  };",
          "  return inner();",
          "}",
        ].join("\n"),
        errors: commentOn(3),
      },
    ],
  );
});

test("TSDoc above a function and comments outside function bodies pass", () => {
  run(
    [
      { code: "/**\n * Returns one.\n */\nfunction one(): number {\n  return 1;\n}" },
      { code: "// the file's value\nconst value = 1;" },
      { code: "const total = 1 + 2; // trailing" },
      { code: "const one = (): number => 1; // after the body" },
      { code: "function noop(): void {} // after the closing brace" },
      { code: "interface Shape {\n  // the size\n  readonly size: number;\n}" },
      { code: "class Sample {\n  /** The size. */\n  readonly size = 1;\n}" },
    ],
    [],
  );
});
