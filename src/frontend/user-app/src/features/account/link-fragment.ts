import { useLocation, useNavigate } from "@tanstack/react-router";
import { useEffect, useState } from "react";

/**
 * What a link of an e-mail carries in the fragment of its address.
 */
export interface LinkFragment {
  /** The id of the account the link was sent to, as text. The server judges it. */
  readonly accountId: string;

  /** The token that proves the link was sent to the address of the account. The server judges it. */
  readonly token: string;
}

/**
 * What {@link useLinkFragment} gives a page.
 */
export interface PageLink {
  /** The account id and the token of the last link the address had, or nothing when it never had one. */
  readonly link: LinkFragment | undefined;

  /**
   * How many links arrived after the first render of the page. A page gives the part that works with the link this
   * number as its `key`, so a later link starts that part anew, as a new open of the page does.
   */
  readonly laterLinks: number;
}

const idName = "id";

const tokenName = "token";

const leadingHash = /^#/u;

/**
 * Splits one part of a fragment at its first equals sign, so a value may hold one.
 *
 * @param part - One part of the fragment, as `name=value`.
 * @returns The name and the value; the value is empty for a part with no equals sign.
 */
const toNameAndValue = (part: string): readonly [string, string] => {
  const separator = part.indexOf("=");
  return separator < 0 ? [part, ""] : [part.slice(0, separator), part.slice(separator + 1)];
};

/**
 * Reads the account id and the token from the fragment of a link of an e-mail, which has the form
 * `id=<account id>&token=<token>`. The two parts may come in either order, and a part with another name is left
 * out. The values are taken as they are given, with no decoding: the router's location holds the fragment decoded.
 * Nothing is judged about a value but that it is not empty; the server judges both.
 *
 * @param hash - The fragment of the address, with or without its `#`.
 * @returns The account id and the token, or nothing when one of them is missing or empty.
 */
export const readLinkFragment = (hash: string): LinkFragment | undefined => {
  const parts = new Map(hash.replace(leadingHash, "").split("&").map(toNameAndValue));
  const accountId = parts.get(idName) ?? "";
  const token = parts.get(tokenName) ?? "";

  return accountId === "" || token === "" ? undefined : { accountId, token };
};

/**
 * Gives a page the account id and the token of the link in its address, and takes the fragment out of the address.
 *
 * The fragment of the router's location is read at the first render and each time it changes, and the last link is
 * kept for the life of the page, so the page still has it after the fragment is gone. A link that arrives later,
 * as when a user pastes the link of an e-mail into a tab that already shows the page, takes the place of the link
 * before it and is counted, the same link again too. A later fragment that is no link changes nothing. Every
 * fragment is removed with a replacing move to the same path: a link or not, at the first render or later, so no
 * token stays in the address bar and "Back" does not bring it back. That is all a page can do: the history list of
 * the browser has already recorded the address the tab first loaded, with its fragment, and no code of a page can
 * take it out. So a reset link that was opened and not used stays a working link in that list until it expires,
 * and the lifetime of the token on the server is what limits it.
 *
 * The values live in the state of the page only: the hook writes them nowhere else.
 *
 * @returns The link, or nothing when the address never had one, and how many links arrived after the first render.
 */
export const useLinkFragment = (): PageLink => {
  const hash = useLocation({ select: (location) => location.hash });
  const navigate = useNavigate();
  const [read, setRead] = useState(() => ({ hash, link: readLinkFragment(hash), laterLinks: 0 }));

  if (hash !== read.hash) {
    const later = readLinkFragment(hash);
    setRead({
      hash,
      link: later ?? read.link,
      laterLinks: later === undefined ? read.laterLinks : read.laterLinks + 1,
    });
  }

  useEffect(() => {
    if (hash !== "") {
      void navigate({ to: ".", hash: "", replace: true });
    }
  }, [hash, navigate]);

  return { link: read.link, laterLinks: read.laterLinks };
};
