import { AST_NODE_TYPES } from "@typescript-eslint/utils";
import { createRule } from "./create-rule.ts";
import type { FunctionNode } from "./function-body.ts";

const maxBodyLineCount = 60;

/**
 * Counts a function body's lines the way the backend's member-body rule (R-37) does. A block body counts every line
 * between its braces, blank lines included, so an empty or one-line body counts 0. An arrow expression body counts
 * the physical lines of its expression, without a `=>` line before it or parentheses around it.
 *
 * @param node - The function.
 * @returns The number of lines its body counts.
 */
const bodyLineCount = (node: FunctionNode): number =>
  node.body.type === AST_NODE_TYPES.BlockStatement
    ? Math.max(0, node.body.loc.end.line - node.body.loc.start.line - 1)
    : node.body.loc.end.line - node.body.loc.start.line + 1;

/**
 * Local rule `max-body-lines`: a function body has at most 60 lines between its braces. It checks function
 * declarations, function expressions (class and object methods, getters and setters included) and arrow functions.
 * A nested function's lines count toward the function around it, and the nested function is checked on its own too.
 */
export const maxBodyLines = createRule({
  name: "max-body-lines",
  meta: {
    type: "suggestion",
    docs: { description: "Function bodies of 60 lines or fewer, counted between the body's braces" },
    messages: { tooLong: "This function body has {{count}} lines; a function body has at most {{max}} lines." },
    schema: [],
    defaultOptions: [],
  },
  create: (context) => {
    const check = (node: FunctionNode): void => {
      const count = bodyLineCount(node);
      if (count > maxBodyLineCount) {
        context.report({
          node,
          loc: { start: node.loc.start, end: node.body.loc.start },
          messageId: "tooLong",
          data: { count, max: maxBodyLineCount },
        });
      }
    };
    return { ArrowFunctionExpression: check, FunctionDeclaration: check, FunctionExpression: check };
  },
});
