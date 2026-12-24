import type { TSESLint, TSESTree } from "@typescript-eslint/utils";
import { AST_NODE_TYPES } from "@typescript-eslint/utils";
import { createRule } from "./create-rule.ts";
import { arrowToken } from "./function-body.ts";
import type { FunctionNode } from "./function-body.ts";

type SourceRange = readonly [number, number];

/**
 * Finds the source range a comment must not sit in: a block body from its opening to its closing brace, and an arrow
 * expression body from the end of its `=>` to the end of the arrow function, parentheses included.
 *
 * @param node - The function.
 * @param sourceCode - The source code of the linted file.
 * @returns The start and end offsets of the body.
 */
const bodyRange = (node: FunctionNode, sourceCode: Readonly<TSESLint.SourceCode>): SourceRange => {
  if (node.body.type === AST_NODE_TYPES.BlockStatement || node.type !== AST_NODE_TYPES.ArrowFunctionExpression) {
    return node.body.range;
  }
  return [arrowToken(node, sourceCode)?.range[1] ?? node.body.range[0], node.range[1]];
};

const isInside = (comment: TSESTree.Comment, range: SourceRange): boolean =>
  comment.range[0] > range[0] && comment.range[1] < range[1];

/**
 * Local rule `no-body-comments`: no comment inside a function body. Line, block and JSX comments count, and so does
 * TSDoc on a function nested in a body. TSDoc above a function and comments outside function bodies pass. A comment
 * inside nested bodies is reported once.
 */
export const noBodyComments = createRule({
  name: "no-body-comments",
  meta: {
    type: "suggestion",
    docs: { description: "No comments inside function bodies, JSX comments included" },
    messages: {
      bodyComment: "A comment inside a function body is not allowed; put its text in the TSDoc above the function.",
    },
    schema: [],
    defaultOptions: [],
  },
  create: (context) => {
    const bodies: SourceRange[] = [];
    const addBody = (node: FunctionNode): void => {
      bodies.push(bodyRange(node, context.sourceCode));
    };
    const reportBodyComments = (): void => {
      for (const comment of context.sourceCode.getAllComments()) {
        if (bodies.some((range) => isInside(comment, range))) {
          context.report({ loc: comment.loc, messageId: "bodyComment" });
        }
      }
    };
    return {
      ArrowFunctionExpression: addBody,
      FunctionDeclaration: addBody,
      FunctionExpression: addBody,
      "Program:exit": reportBodyComments,
    };
  },
});
