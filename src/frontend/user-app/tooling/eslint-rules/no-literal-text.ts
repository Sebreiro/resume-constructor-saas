import { createRule } from "./create-rule.ts";

const translationFiles = "it belongs in a translation file under src/shared/i18n/locales/ and is read by its key.";

/**
 * Local rule `no-literal-text`: a component holds no screen text.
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
  create: () => ({}),
});
