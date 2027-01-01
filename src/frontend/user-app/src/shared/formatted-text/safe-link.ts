const refusedSign = /[\p{White_Space}\p{Cc}\\]/u;

const webStart = /^https?:\/\/([^/?#]+)/i;

const mailStart = /^mailto:([^?]*)/i;

const schemeStart = /^[a-z][a-z0-9+.-]*:/i;

const hostWithPort = /^[^/?#:]+\.[^/?#:]+:\d/;

const maxMailAddressLength = 254;

const isMailAddress = (text: string): boolean => {
  const [name = "", host = "", ...rest] = text.split("@");
  const dot = host.slice(1, -1).indexOf(".");
  return text.length <= maxMailAddressLength && rest.length === 0 && name !== "" && dot >= 0;
};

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

/**
 * Tells whether a run of a formatted text may link to an address: an address {@link isSafeWebLink} accepts, or a
 * `mailto` address of one mailbox. Every other scheme, such as `javascript`, is refused. The server has the same rule
 * and the last word; the app checks before it makes a link.
 *
 * @param address - The address, as it is stored, pasted or was typed.
 * @returns Whether the address may be used as a link.
 */
export const isSafeLink = (address: string): boolean => {
  const mailbox = mailStart.exec(address)?.[1];
  return mailbox === undefined ? isSafeWebLink(address) : isMailAddress(mailbox) && !refusedSign.test(address);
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
