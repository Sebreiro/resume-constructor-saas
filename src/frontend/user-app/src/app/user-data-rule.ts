import { hashKey, useQuery } from "@tanstack/react-query";
import type { QueryClient } from "@tanstack/react-query";
import { useEffect, useState } from "react";
import { dropUserData, sessionQueryOptions } from "@/api";
import type { SessionResponseDto } from "@/api";
import { focusPageTitle } from "@/shared/ui";

const sessionKey = sessionQueryOptions().queryKey;

const sessionQueryHash = hashKey(sessionKey);

/**
 * Names the account of a session answer. The answer holds no id of the account, so the e-mail address stands for it:
 * no route of the server changes the address of an account.
 *
 * @param session - The session answer.
 * @returns The address of a signed-in answer, an empty text when such an answer holds none, and nothing for a
 * signed-out answer.
 */
const accountOf = (session: SessionResponseDto): string | undefined =>
  session.state === "SignedIn" ? (session.email ?? "") : undefined;

/**
 * Starts the rule that keeps the data of one user from the next one on the same browser. The cache of the app outlives
 * a session, so the rule follows the session answer in the cache, whatever brought it there: a sign-out, a request
 * that said the session is gone, a session that ended in another tab, or a sign-in of another person. As soon as an
 * answer names another account than the answer before it, or none, every cached answer with data of a user is dropped.
 * That happens in the same step in which the answer is stored, so before any part of the page is drawn with it.
 *
 * An answer that names the same account again changes nothing, also when it holds another language. A session request
 * that failed is no answer, and so is a session that is not known for a moment: the rule remembers the last account
 * and compares it with the next answer. The rule asks the server for nothing.
 *
 * It is one half of the isolation of accounts in the browser. The other half is {@link usePageOfAccount}, which puts a
 * new page in the place of the one that is open.
 *
 * @param queryClient - The query client whose cache the rule follows.
 * @returns A function that ends the rule.
 */
export const userDataRule = (queryClient: QueryClient): (() => void) => {
  let lastAccount: string | undefined;

  return queryClient.getQueryCache().subscribe(({ type, query }) => {
    const session =
      type === "updated" && query.queryHash === sessionQueryHash ? queryClient.getQueryData(sessionKey) : undefined;
    if (session === undefined || accountOf(session) === lastAccount) {
      return;
    }
    lastAccount = accountOf(session);
    dropUserData(queryClient);
  });
};

/**
 * Numbers the page of a signed-in user by its account: the number grows when the session answer names another account
 * while the page is open. The guard `RequireSession` gives it to its screen as the React `key`, so an open page of the
 * last account leaves with everything its parts remember, such as a typed text, a message or a failure, and the page of
 * the next account starts anew. The cache rule alone cannot do that: it clears what the server answered and not what a
 * part of the page holds.
 *
 * The number stays while the session is asked again or is not known, and when the first answer arrives, so a page that
 * waits for its session is not replaced. After a change keyboard focus goes to the title of the page, because the
 * element that had it is gone.
 *
 * @returns The number, 0 for the first account of the page.
 */
export const usePageOfAccount = (): number => {
  const { data: session } = useQuery(sessionQueryOptions());
  const account = session === undefined ? undefined : accountOf(session);
  const [shown, setShown] = useState({ account, number: 0 });

  if (account !== undefined && account !== shown.account) {
    setShown({ account, number: shown.account === undefined ? shown.number : shown.number + 1 });
  }

  useEffect(() => {
    if (shown.number > 0) {
      focusPageTitle();
    }
  }, [shown.number]);

  return shown.number;
};
