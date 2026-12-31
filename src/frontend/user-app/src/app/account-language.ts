import { useQuery } from "@tanstack/react-query";
import { useEffect } from "react";
import { sessionQueryOptions, useSetLanguage } from "@/api";
import { adoptLanguage } from "@/shared/i18n";
import type { Language } from "@/shared/i18n";

/**
 * Joins the interface language to the account. The join lives in the app shell, because the shared translation
 * module may not import the api module and the header is the place that has both.
 *
 * It reads the app's one session query and does two things.
 *
 * - Each time the session answer turns to signed in, on a first load of a signed-in user and after a sign-in alike,
 *   it hands the language of the account to `adoptLanguage`. That function takes the language over only when this
 *   browser has no saved choice and the app has the language, so a choice of this browser is never overwritten and a
 *   code the app does not know changes nothing.
 * - It returns the callback for the language select. For a signed-in user a choice is also saved to the account,
 *   with the language call. A failure of that call is swallowed: nothing is shown, the page and the browser keep the
 *   new language, and the account keeps the old one. A lost session is still seen by the 401 rule of the query
 *   client. For a visitor the callback does nothing, and no request is sent.
 *
 * @returns The callback to pass to the language select as `onChoose`.
 */
export const useAccountLanguage = (): ((language: Language) => void) => {
  const { data: session } = useQuery(sessionQueryOptions());
  const { mutate: saveToAccount } = useSetLanguage();
  const isSignedIn = session?.state === "SignedIn";
  const accountLanguage = isSignedIn ? session.language : undefined;

  useEffect(() => {
    if (typeof accountLanguage === "string") {
      void adoptLanguage(accountLanguage);
    }
  }, [accountLanguage]);

  return (language) => {
    if (isSignedIn) {
      saveToAccount({ data: { language } });
    }
  };
};
