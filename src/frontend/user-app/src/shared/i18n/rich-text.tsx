import type { InterpolationMap, ParseKeys, TFunctionReturn } from "i18next";
import type { ReactElement } from "react";
import type { resources } from "./resources";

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
  /** The values of the placeholders of the text. */
  readonly values?: InterpolationMap<TFunctionReturn<Ns, Key, { context: undefined }>>;
}

/**
 * Renders one text of the translation files whose words between marks become elements. Not built yet: it renders
 * nothing.
 *
 * @typeParam Ns - The namespace of the text.
 * @typeParam Key - The key of the text in that namespace.
 * @param props - The namespace, the key, the elements of the marks and the values.
 * @returns Nothing.
 */
export const RichText = <const Ns extends RichTextNamespace, const Key extends RichTextKey<Ns>>(
  props: RichTextProps<Ns, Key>,
) => {
  void props;
  return null;
};
