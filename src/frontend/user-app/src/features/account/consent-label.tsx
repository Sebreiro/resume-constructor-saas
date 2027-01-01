import { RichText } from "@/shared/i18n";
import { TextLink } from "@/shared/ui";

/**
 * The label of the consent box: the sentence with a link to each document. Each link opens a new tab, so the form
 * keeps what was typed, and a click on a link follows it without ticking the box. The sign-up form and the consent
 * form of a Google sign-up both use it, so the acceptance reads the same on both pages.
 *
 * @returns The sentence with its two links.
 */
export const ConsentLabel = () => (
  <RichText
    ns="account"
    i18nKey="signUp.consent"
    marks={{ terms: <TextLink href="/terms" newTab />, privacy: <TextLink href="/privacy" newTab /> }}
  />
);
