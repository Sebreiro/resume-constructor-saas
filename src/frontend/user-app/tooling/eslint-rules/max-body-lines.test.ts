import { RuleTester } from "@typescript-eslint/rule-tester";
import type { InvalidTestCase, ValidTestCase } from "@typescript-eslint/rule-tester";
import { afterAll, test } from "vitest";
import { maxBodyLines } from "./max-body-lines.ts";

RuleTester.afterAll = afterAll;
RuleTester.describe = (_text, callback) => {
  callback();
};
RuleTester.it = (_text, callback) => {
  callback();
};

const ruleTester = new RuleTester({ languageOptions: { parserOptions: { ecmaFeatures: { jsx: true } } } });

const run = (valid: readonly ValidTestCase<[]>[], invalid: readonly InvalidTestCase<"tooLong", []>[]): void => {
  ruleTester.run("max-body-lines", maxBodyLines, { valid, invalid });
};

const lines = (count: number, line: (index: number) => string): string =>
  Array.from({ length: count }, (_, index) => line(index)).join("\n");

const statements = (count: number, indent = "  "): string =>
  lines(count, (index) => `${indent}total += ${String(index)};`);

const listItems = (count: number): string => lines(count, (index) => `      <li>Item ${String(index)}</li>`);

const functionWithBody = (count: number): string => `let total = 0;\nfunction add(): void {\n${statements(count)}\n}`;

const tooLong = (count: number): InvalidTestCase<"tooLong", []>["errors"] => [
  { messageId: "tooLong", data: { count, max: 60 } },
];

test("a function body of 60 lines between its braces passes", () => {
  run([{ code: functionWithBody(60) }], []);
});

test("a function body of 61 lines between its braces is reported", () => {
  run([], [{ code: functionWithBody(61), errors: tooLong(61) }]);
});

test("blank lines inside a body count toward its 60 lines", () => {
  run(
    [{ code: `let total = 0;\nfunction add(): void {\n${statements(29)}\n\n${statements(29)}\n\n}` }],
    [
      {
        code: `let total = 0;\nfunction add(): void {\n${statements(30)}\n\n${statements(29)}\n\n}`,
        errors: tooLong(61),
      },
    ],
  );
});

test("JSX lines inside a component body count toward its 60 lines", () => {
  const component = (items: number): string =>
    `function Panel() {\n  return (\n    <ul>\n${listItems(items)}\n    </ul>\n  );\n}`;
  run([{ code: component(56) }], [{ code: component(57), errors: tooLong(61) }]);
});

test("an arrow expression body counts the physical lines of its expression", () => {
  const list = (items: number): string =>
    `const list = (): number[] =>\n  [\n${lines(items, (index) => `    ${String(index)},`)}\n  ];`;
  const panel = (items: number): string => `const Panel = () => (\n    <ul>\n${listItems(items)}\n    </ul>\n);`;
  run(
    [{ code: list(58) }, { code: panel(58) }],
    [
      { code: list(59), errors: tooLong(61) },
      { code: panel(59), errors: tooLong(61) },
    ],
  );
});

test("an empty body passes", () => {
  run(
    [
      { code: "function noop(): void {}" },
      { code: "const noop = (): void => {};" },
      { code: "class Sample {\n  run(): void {}\n}" },
      { code: "function one(): number { return 1; }" },
    ],
    [],
  );
});

test("the signature does not count toward the body", () => {
  const parameters = lines(10, (index) => `  value${String(index)}: number,`);
  run([{ code: `let total = 0;\nfunction add(\n${parameters}\n): void {\n${statements(60)}\n}` }], []);
});

test("a method, a getter and a function expression body over 60 lines are reported", () => {
  run(
    [],
    [
      {
        code: `let total = 0;\nclass Sample {\n  run(): void {\n${statements(61, "    ")}\n  }\n}`,
        errors: tooLong(61),
      },
      {
        code: [
          "let total = 0;",
          "const sample = {",
          "  get value(): number {",
          statements(60, "    "),
          "    return total;",
          "  },",
          "};",
        ].join("\n"),
        errors: tooLong(61),
      },
      { code: `let total = 0;\nconst add = function (): void {\n${statements(61)}\n};`, errors: tooLong(61) },
    ],
  );
});

test("a nested function's lines count toward its enclosing function", () => {
  const inner = `  const inner = (): void => {\n${statements(10, "    ")}\n  };`;
  run(
    [{ code: `let total = 0;\nfunction outer(): void {\n${inner}\n${statements(48)}\n}` }],
    [{ code: `let total = 0;\nfunction outer(): void {\n${inner}\n${statements(49)}\n}`, errors: tooLong(61) }],
  );
});
