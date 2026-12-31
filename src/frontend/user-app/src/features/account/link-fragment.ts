/**
 * What a link of an e-mail carries in the fragment of its address.
 */
export interface LinkFragment {
  /** The id of the account the link was sent to, as text. */
  readonly accountId: string;

  /** The token that proves the link was sent to the address of the account. */
  readonly token: string;
}

/**
 * Reads the account id and the token from the fragment of a link. Not written yet: it gives nothing.
 *
 * @param hash - The fragment of the address.
 * @returns Nothing.
 */
export const readLinkFragment = (hash: string): LinkFragment | undefined => (hash === "" ? undefined : undefined);

/**
 * Gives a page the account id and the token of the link that opened it. Not written yet: it gives nothing.
 *
 * @returns Nothing.
 */
export const useLinkFragment = (): LinkFragment | undefined => readLinkFragment("");
