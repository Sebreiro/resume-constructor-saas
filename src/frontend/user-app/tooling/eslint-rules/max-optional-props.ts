import { AST_NODE_TYPES, ESLintUtils } from "@typescript-eslint/utils";
import ts from "typescript";
import { createRule } from "./create-rule.ts";
import type { FunctionNode } from "./function-body.ts";

const maxOwnOptionalProps = 3;

const componentNamePattern = /^[A-Z]/;

/**
 * Finds the name a function is known by: the name of a function declaration or function expression, or the name of
 * the variable an arrow function or function expression is assigned to.
 *
 * @param node - The function.
 * @returns The name, or `undefined` for an anonymous function that no variable names.
 */
const functionName = (node: FunctionNode): string | undefined => {
  if (node.type !== AST_NODE_TYPES.ArrowFunctionExpression && node.id !== null) {
    return node.id.name;
  }
  const { parent } = node;
  return parent.type === AST_NODE_TYPES.VariableDeclarator && parent.id.type === AST_NODE_TYPES.Identifier
    ? parent.id.name
    : undefined;
};

/**
 * Tells whether a declaration belongs to a library, such as React's or the DOM's attribute types, rather than to the
 * app's own source.
 *
 * @param declaration - The declaration of a property.
 * @param program - The TypeScript program of the linted file.
 * @returns `true` for a declaration in a library file.
 */
const isLibraryDeclaration = (declaration: ts.Declaration, program: ts.Program): boolean => {
  const sourceFile = declaration.getSourceFile();
  return (
    program.isSourceFileFromExternalLibrary(sourceFile) ||
    program.isSourceFileDefaultLibrary(sourceFile) ||
    sourceFile.fileName.includes("/node_modules/")
  );
};

/**
 * Tells whether a property of a props type is an optional prop of the component's own: optional, and declared in the
 * app's source. A property that only a library declares is native pass-through.
 *
 * @param property - The property symbol.
 * @param program - The TypeScript program of the linted file.
 * @returns `true` for an optional own prop.
 */
const isOwnOptionalProp = (property: ts.Symbol, program: ts.Program): boolean =>
  (property.flags & ts.SymbolFlags.Optional) !== 0 &&
  (property.declarations ?? []).some((declaration) => !isLibraryDeclaration(declaration, program));

/**
 * Local rule `max-optional-props`: a component has at most 3 optional props of its own. A component is a function
 * whose name, or the name of the variable it is assigned to, starts with an upper-case letter, as React names
 * components. Its props type is the type of its first parameter, read through the type checker, so props from a base
 * type, an intersection or `Omit` are counted as TypeScript sees them. Optional props declared in the app's source
 * count. Props that only React's or the DOM's attribute types declare are the native pass-through, which counts as one
 * prop outside the 3, so they never make a component fail.
 */
export const maxOptionalProps = createRule({
  name: "max-optional-props",
  meta: {
    type: "suggestion",
    docs: { description: "Components have at most 3 optional props of their own" },
    messages: {
      tooManyOptionalProps:
        "This component has {{count}} optional props of its own; a component has at most {{max}}, and native " +
        "attributes passed through count as one prop outside them. Move the extra options into a variant component.",
    },
    schema: [],
    defaultOptions: [],
  },
  create: (context) => {
    const services = ESLintUtils.getParserServices(context);
    const checker = services.program.getTypeChecker();
    const check = (node: FunctionNode): void => {
      const name = functionName(node);
      const propsParameter = node.params[0];
      if (name === undefined || !componentNamePattern.test(name) || propsParameter === undefined) {
        return;
      }
      const propsType = checker.getApparentType(services.getTypeAtLocation(propsParameter));
      const count = propsType
        .getProperties()
        .filter((property) => isOwnOptionalProp(property, services.program)).length;
      if (count > maxOwnOptionalProps) {
        context.report({
          node: propsParameter,
          messageId: "tooManyOptionalProps",
          data: { count, max: maxOwnOptionalProps },
        });
      }
    };
    return { ArrowFunctionExpression: check, FunctionDeclaration: check, FunctionExpression: check };
  },
});
