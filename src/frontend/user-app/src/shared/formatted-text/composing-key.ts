/**
 * The key code of a press that an input method took.
 */
const takenByInputMethod = 229;

/**
 * Tells of a key press whether it belongs to a composition: to a word an input method still puts together, as for
 * Japanese, Chinese or Korean. Such a press, mostly Enter or Escape, answers the input method and means nothing to the
 * form.
 *
 * Most browsers say so with `isComposing`. Safari ends the composition first and sends the key that ended it after
 * that, no longer as composing. Only its key code then tells it from a press of the user: no other member of the event
 * does, and the time since the end does not either, because Firefox enters an emoji as a composition too, and an Enter
 * may follow it at once.
 *
 * @param press - The key press: what it says of itself, and its key code.
 * @returns `true` when the press belongs to a composition.
 */
// eslint-disable-next-line @typescript-eslint/no-deprecated
export const isComposingKey = ({ isComposing, keyCode }: KeyboardEvent): boolean =>
  isComposing || keyCode === takenByInputMethod;
