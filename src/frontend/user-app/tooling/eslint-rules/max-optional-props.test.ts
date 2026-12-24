import { fileURLToPath } from "node:url";
import { RuleTester } from "@typescript-eslint/rule-tester";
import type { InvalidTestCase, ValidTestCase } from "@typescript-eslint/rule-tester";
import { afterAll, test } from "vitest";
import { maxOptionalProps } from "./max-optional-props.ts";

RuleTester.afterAll = afterAll;
RuleTester.describe = (_text, callback) => {
  callback();
};
RuleTester.it = (_text, callback) => {
  callback();
};

const appDirectory = fileURLToPath(new URL("../..", import.meta.url));

const ruleTester = new RuleTester({
  languageOptions: {
    parserOptions: {
      ecmaFeatures: { jsx: true },
      projectService: { allowDefaultProject: ["*.tsx"] },
      tsconfigRootDir: appDirectory,
    },
  },
});

const filename = "max-optional-props-sample.tsx";

const run = (valid: readonly string[], invalid: readonly InvalidTestCase<"tooManyOptionalProps", []>[]): void => {
  const validCases: ValidTestCase<[]>[] = valid.map((code) => ({ code, filename }));
  ruleTester.run("max-optional-props", maxOptionalProps, {
    valid: validCases,
    invalid: invalid.map((item) => ({ ...item, filename })),
  });
};

const tooMany = (count: number): InvalidTestCase<"tooManyOptionalProps", []>["errors"] => [
  { messageId: "tooManyOptionalProps", data: { count, max: 3 } },
];

const ownProps = (count: number): string =>
  Array.from({ length: count }, (_, index) => `  readonly option${String(index)}?: string;`).join("\n");

const buttonComponent = (count: number): string =>
  [
    'import type { ButtonHTMLAttributes } from "react";',
    `type Props = ButtonHTMLAttributes<HTMLButtonElement> & {\n${ownProps(count)}\n};`,
    "export const Sample = ({ option0, ...native }: Props) => <button {...native} title={option0} />;",
  ].join("\n");

test("a component with 3 optional own props and native button attributes passes", () => {
  run([buttonComponent(3)], []);
});

test("a component with 4 optional own props and native button attributes is reported", () => {
  run([], [{ code: buttonComponent(4), errors: tooMany(4) }]);
});

test("native attributes and children passed through do not count toward the own props", () => {
  run(
    [
      [
        'import type { ButtonHTMLAttributes, PropsWithChildren } from "react";',
        "type Props = PropsWithChildren<ButtonHTMLAttributes<HTMLButtonElement>>;",
        "export const Plain = (props: Props) => <button {...props} />;",
      ].join("\n"),
    ],
    [],
  );
});

test("required props do not count, and optional props of a base type in the app count", () => {
  run(
    [
      [
        `interface Props {\n  readonly first: string;\n  readonly second: string;\n${ownProps(3)}\n}`,
        "export const Sample = ({ first }: Props) => <span>{first}</span>;",
      ].join("\n"),
    ],
    [
      {
        code: [
          "interface BaseProps {\n  readonly tone?: string;\n  readonly size?: string;\n}",
          "interface Props extends BaseProps {\n  readonly label?: string;\n  readonly hint?: string;\n}",
          "export const Sample = ({ label }: Props) => <span>{label}</span>;",
        ].join("\n"),
        errors: tooMany(4),
      },
    ],
  );
});

test("a component written as a function declaration, a function expression or a typed arrow is checked", () => {
  const props = `interface Props {\n${ownProps(4)}\n}`;
  run(
    [],
    [
      {
        code: `${props}\nexport function Sample({ option0 }: Props) {\n  return <span>{option0}</span>;\n}`,
        errors: tooMany(4),
      },
      {
        code: `${props}\nexport const Sample = function ({ option0 }: Props) {\n  return <span>{option0}</span>;\n};`,
        errors: tooMany(4),
      },
      {
        code: [
          'import type { FC } from "react";',
          props,
          "export const Sample: FC<Props> = ({ option0 }) => <span>{option0}</span>;",
        ].join("\n"),
        errors: tooMany(4),
      },
    ],
  );
});

test("a function whose name is not PascalCase is not a component and is not checked", () => {
  run([`interface Options {\n${ownProps(5)}\n}\nexport const describe = (options: Options) => options.option0;`], []);
});
