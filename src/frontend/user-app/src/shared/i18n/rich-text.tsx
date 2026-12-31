import type { InterpolationMap, ParseKeys, PostProcessorModule, TFunctionReturn } from "i18next";
import type { ReactElement } from "react";
import { Trans } from "react-i18next";
import type { resources } from "./resources";

const markTag = /<(\/?)([A-Za-z][A-Za-z0-9]*)>/g;

const processorName = "richTextMarks";

/**
 * The name a mark has while the translation library reads the text. The library reads a mark as an HTML tag, and
 * a tag named after an HTML element with no content, such as `link`, cannot hold words there; a name with this
 * prefix is no such element.
 *
 * @param name - The name of the mark in the translation files.
 * @returns The name the library reads.
 */
const toSafeName = (name: string): string => `mark-${name}`;

const isNames = (value: unknown): value is readonly string[] =>
  Array.isArray(value) && value.every((name) => typeof name === "string");

/**
 * The step of the translation instance that prepares a text of {@link RichText}: it renames the marks the caller
 * named, and only those, to the names of {@link toSafeName}. The instance registers it once, and only a call of
 * `RichText` asks for it, with the names of its marks in the call's option `richTextMarks`. It runs after the
 * values are put into the text, where every value is already escaped, so a value never becomes a mark.
 */
export const richTextMarks: PostProcessorModule = {
  type: "postProcessor",
  name: processorName,
  process: (text, _key, options) => {
    const names: unknown = options[processorName];
    if (!isNames(names)) {
      return text;
    }
    return text.replaceAll(markTag, (tag: string, slash: string, name: string) =>
      names.includes(name) ? `<${slash}${toSafeName(name)}>` : tag,
    );
  },
};

/**
 * The name of a namespace of the translation files.
 */
export type RichTextNamespace = keyof (typeof resources)["en"];

/**
 * The key of a text of one namespace, as the English file has it.
 *
 * @typeParam Ns - The namespace the key is read from.
 */
export type RichTextKey<Ns extends RichTextNamespace> = ParseKeys<Ns>;

/**
 * The props of {@link RichText}.
 *
 * @typeParam Ns - The namespace of the text.
 * @typeParam Key - The key of the text in that namespace.
 */
export interface RichTextProps<
  Ns extends RichTextNamespace = RichTextNamespace,
  Key extends RichTextKey<Ns> = RichTextKey<Ns>,
> {
  /** The namespace of the text. */
  readonly ns: Ns;
  /** The key of the text in the namespace. A key that is not in the English file fails the type check. */
  readonly i18nKey: Key;
  /** The element each mark of the text becomes, by mark name. The words between the marks become its children. */
  readonly marks: Readonly<Record<string, ReactElement>>;
  /**
   * The values of the placeholders of the text. No screen passes values yet: the three texts with marks have no
   * placeholder, and the one text with a placeholder has no mark. The prop is kept so that a text with both needs
   * no change here, and the tests of the component prove that a value is shown as text and never as a mark.
   */
  readonly values?: InterpolationMap<TFunctionReturn<Ns, Key, { context: undefined }>>;
}

/**
 * Renders one text of the translation files whose words between marks become elements. A mark is written in the
 * text as `<name>words</name>`, its name in letters and digits: the element given for `name` in `marks` is
 * rendered with the words as its children, so each language places its links in its own word order. The words
 * outside the marks are plain text, and the component adds no element of its own around the text. Nothing else of
 * a text becomes an element: other markup in a text, a mark the caller did not name and a value put into a
 * placeholder are shown as text. The text follows a change of the interface language.
 *
 * It is the one place where the translation library's component for marked texts is used.
 *
 * @typeParam Ns - The namespace of the text.
 * @typeParam Key - The key of the text in that namespace.
 * @param props - The namespace, the key, the elements of the marks and the values.
 * @returns The text, with each named mark as the element given for it.
 */
export const RichText = <const Ns extends RichTextNamespace, const Key extends RichTextKey<Ns>>({
  ns,
  i18nKey,
  marks,
  values,
}: RichTextProps<Ns, Key>) => (
  <Trans
    ns={ns}
    i18nKey={i18nKey}
    components={Object.fromEntries(Object.entries(marks).map(([name, element]) => [toSafeName(name), element]))}
    tOptions={{ postProcess: processorName, [processorName]: Object.keys(marks) }}
    {...(values === undefined ? {} : { values })}
  />
);
