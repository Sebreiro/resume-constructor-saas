import { isEmailAddress } from "@/shared/forms";

const refusedSign = /[\p{White_Space}\p{Cc}\\]/u;

const webStart = /^https?:\/\/([^/?#]+)/i;

const mailLink = /^mailto:([^?]*)(?:\?(.*))?$/is;

const secondAddressSign = /[%,;]/;

const subjectOrBody = /^(?:body(?:=|$)|subject(?:=(?!.*%0[ad])|$))/is;

const schemeStart = /^[a-z][a-z0-9+.-]*:/i;

const hostWithPort = /^[^/?#:]+\.[^/?#:]+:\d/;

/**
 * Tells whether an address may be the address of a web page: an absolute `https` or `http` address with a host. An
 * address with a user name, white space, a control character or a backslash is refused, because a browser reads such
 * an address in another way than a person does.
 *
 * @param address - The address, as it is stored or was typed.
 * @returns Whether the address may be used as a link to a web page.
 */
export const isSafeWebLink = (address: string): boolean => {
  const host = webStart.exec(address)?.[1];
  return host !== undefined && !host.includes("@") && !refusedSign.test(address) && URL.canParse(address);
};

const reachesOnePerson = (mailbox: string, query: string | undefined): boolean => {
  const addsNobody = query === undefined || query.split("&").every((part) => subjectOrBody.test(part));
  return addsNobody && !secondAddressSign.test(mailbox) && isEmailAddress(mailbox);
};

/**
 * Tells whether a run of a formatted text may link to an address: an address {@link isSafeWebLink} accepts, or a
 * `mailto` address that reaches one person. Every other scheme, such as `javascript`, is refused. In a `mailto`
 * address a `%` in the mailbox is refused, because a mail program decodes it and may find a second address there, and
 * so is a comma or a semicolon, because a mail program reads it as the end of one address. After a `?` only `subject`
 * and `body` may follow, because `to`, `cc` and `bcc` add people; a subject with an encoded line break is refused,
 * because the line after it could add people too. The server has the same rule and the last word; the app checks
 * before it makes a link.
 *
 * @param address - The address, as it is stored, pasted or was typed.
 * @returns Whether the address may be used as a link.
 */
export const isSafeLink = (address: string): boolean => {
  const [, mailbox, query] = mailLink.exec(address) ?? [];
  return mailbox === undefined
    ? isSafeWebLink(address)
    : reachesOnePerson(mailbox, query) && !refusedSign.test(address);
};

/**
 * Completes an address a person typed without a scheme, such as `example.test/cv`, with `https://`. The result still
 * has to pass the check of its field.
 *
 * @param address - The typed address, without blanks around it.
 * @returns The address with a scheme; an address that has one, and an empty text, stay as they are.
 */
export const withScheme = (address: string): string => {
  const hasScheme = schemeStart.test(address) && !hostWithPort.test(address);
  return address === "" || hasScheme ? address : `https://${address}`;
};
