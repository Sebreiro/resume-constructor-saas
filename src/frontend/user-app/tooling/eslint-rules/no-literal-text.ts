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
 * @param node - An expression.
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

/**
 * Tells whether an expression can give a literal with a letter as its value: the expression is such a literal, or it
 * is a conditional or a logical expression (`&&`, `||`, `??`) one of whose branches can. The test of a conditional
 * is not read, because its value never reaches the screen.
 *
 * @param node - The value of an attribute or the expression of an expression container.
 * @returns `true` when a literal with a letter is the expression or one of its branches.
 */
const holdsLiteralText = (node: TSESTree.Node): boolean => {
  if (node.type === AST_NODE_TYPES.ConditionalExpression) {
    return holdsLiteralText(node.consequent) || holdsLiteralText(node.alternate);
  }
  if (node.type === AST_NODE_TYPES.LogicalExpression) {
    return holdsLiteralText(node.left) || holdsLiteralText(node.right);
  }
  return isLiteralText(node);
};

const isJsxChild = (node: TSESTree.JSXExpressionContainer): boolean =>
  node.parent.type === AST_NODE_TYPES.JSXElement || node.parent.type === AST_NODE_TYPES.JSXFragment;

/**
 * Finds the value of an attribute, written with or without braces.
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
 * are reported: JSX text; a string literal or a template literal used as a JSX child; and a string literal or a
 * template literal as the value of an attribute a user reads or hears (`aria-label`, `aria-description`,
 * `aria-placeholder`, `aria-roledescription`, `aria-valuetext`, `title`, `alt`, `placeholder` and `label`), written
 * with or without braces. A child or such a value is reported when it is the literal itself, or a conditional or a
 * logical expression (`&&`, `||`, `??`) with the literal in one of its branches, once for the whole expression. Text
 * with no letter, such as digits, punctuation and spaces, passes, and so does every other attribute. The rule reads
 * literals in JSX only: text that reaches the screen through a constant, a prop or a function result is not seen.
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
      if (isJsxChild(node) && holdsLiteralText(node.expression)) {
        context.report({ node, messageId: "literalChild" });
      }
    },
    JSXAttribute: (node) => {
      const { name } = node.name;
      const value = attributeValue(node);
      if (typeof name === "string" && textAttributes.has(name) && value !== undefined && holdsLiteralText(value)) {
        context.report({ node, messageId: "literalAttribute", data: { name } });
      }
    },
  }),
});
