import type { TSESLint, TSESTree } from "@typescript-eslint/utils";

/**
 * A node with a function body: a function declaration, a function expression (which includes class and object
 * methods, getters and setters) or an arrow function.
 */
export type FunctionNode =
  TSESTree.ArrowFunctionExpression | TSESTree.FunctionDeclaration | TSESTree.FunctionExpression;

/**
 * Finds the `=>` token of an arrow function, which comes before its body and before any parentheses around an
 * expression body.
 *
 * @param node - The arrow function.
 * @param sourceCode - The source code of the linted file.
 * @returns The `=>` token, or `null` when the parser produced none.
 */
export const arrowToken = (
  node: TSESTree.ArrowFunctionExpression,
  sourceCode: Readonly<TSESLint.SourceCode>,
): TSESTree.Token | null => sourceCode.getTokenBefore(node.body, { filter: (token) => token.value === "=>" });
