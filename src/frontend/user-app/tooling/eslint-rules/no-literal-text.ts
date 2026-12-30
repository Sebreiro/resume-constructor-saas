import type { TSESTree } from "@typescript-eslint/utils";
import { AST_NODE_TYPES } from "@typescript-eslint/utils";
import { createRule } from "./create-rule.ts";

const translationFiles = "it belongs in a translation file under src/shared/i18n/locales/ and is read by its key.";

/**
 * The attributes whose value a user reads or hears.
 */
const textAttributes = new Set([
  "aria-label",
  "aria-description",
  "aria-placeholder",
  "aria-roledescription",
  "aria-valuetext",
  "title",
  "alt",
  "placeholder",
  "label",
]);

const letterPattern = /\p{L}/u;

const hasLetter = (text: string): boolean => letterPattern.test(text);

/**
 * Tells whether a node is a string literal or a template literal whose own text holds a letter. The expressions
 * inside a template literal are not read, and an escape sequence such as a line break is read as its character.
 *
 * @param node - The value of an attribute or the expression of an expression container.
 * @returns `true` for a literal with a letter.
 */
const isLiteralText = (node: TSESTree.Node): boolean => {
  if (node.type === AST_NODE_TYPES.Literal) {
    return typeof node.value === "string" && hasLetter(node.value);
  }
  return (
    node.type === AST_NODE_TYPES.TemplateLiteral &&
    node.quasis.some((quasi) => hasLetter(quasi.value.cooked ?? quasi.value.raw))
  );
};

const isJsxChild = (node: TSESTree.JSXExpressionContainer): boolean =>
  node.parent.type === AST_NODE_TYPES.JSXElement || node.parent.type === AST_NODE_TYPES.JSXFragment;

/**
 * Finds the literal an attribute holds as its value, written with or without braces.
 *
 * @param attribute - The attribute.
 * @returns The value, the expression inside its braces, or `undefined` for an attribute with no value.
 */
const attributeValue = (attribute: TSESTree.JSXAttribute): TSESTree.Node | undefined => {
  const { value } = attribute;
  if (value === null) {
    return undefined;
  }
  return value.type === AST_NODE_TYPES.JSXExpressionContainer ? value.expression : value;
};

/**
 * Local rule `no-literal-text`: a component holds no screen text, which lives in the translation files. Three places
 * are reported: JSX text; a string literal or a template literal used directly as a JSX child; and a string literal
 * or a template literal as the value of an attribute a user reads or hears (`aria-label`, `aria-description`,
 * `aria-placeholder`, `aria-roledescription`, `aria-valuetext`, `title`, `alt`, `placeholder` and `label`), written
 * with or without braces. Text with no letter, such as digits, punctuation and spaces, passes, and so does every
 * other attribute. The rule reads literals in JSX only: text that reaches the screen through a constant, a prop, a
 * function result or a larger expression is not seen.
 */
export const noLiteralText = createRule({
  name: "no-literal-text",
  meta: {
    type: "problem",
    docs: { description: "Screen text lives in the translation files" },
    messages: {
      literalText: `Screen text is written as JSX text; ${translationFiles}`,
      literalChild: `Screen text is written as a string in a JSX child; ${translationFiles}`,
      literalAttribute: `Screen text is written as the value of the attribute {{name}}; ${translationFiles}`,
    },
    schema: [],
    defaultOptions: [],
  },
  create: (context) => ({
    JSXText: (node) => {
      if (hasLetter(node.value)) {
        context.report({ node, messageId: "literalText" });
      }
    },
    JSXExpressionContainer: (node) => {
      if (isJsxChild(node) && isLiteralText(node.expression)) {
        context.report({ node, messageId: "literalChild" });
      }
    },
    JSXAttribute: (node) => {
      const { name } = node.name;
      const value = attributeValue(node);
      if (typeof name === "string" && textAttributes.has(name) && value !== undefined && isLiteralText(value)) {
        context.report({ node, messageId: "literalAttribute", data: { name } });
      }
    },
  }),
});
