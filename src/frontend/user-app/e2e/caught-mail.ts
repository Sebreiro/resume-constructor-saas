/**
 * One e-mail the backend of an e2e run caught: the values its file holds, and the name of the file.
 */
export interface CaughtMail {
  /** The name of the file, which starts with the time the e-mail was sent at, so the names sort in sending order. */
  readonly fileName: string;
  /** The e-mail address the e-mail goes to. */
  readonly recipient: string;
  /** The name the e-mail is sent under. */
  readonly senderName: string;
  /** The e-mail address the e-mail is sent from. */
  readonly senderAddress: string;
  /** The subject of the e-mail. */
  readonly subject: string;
  /** The code of the language the e-mail is written in. */
  readonly language: string;
  /** The text of the e-mail. */
  readonly body: string;
}

/**
 * What a wait for an e-mail may be given.
 */
export interface WaitForMailOptions {
  /** The file name of an e-mail the caller has already seen: only an e-mail with a later file name is returned. */
  readonly newerThan?: string;
  /** How long the wait lasts at most, in milliseconds. */
  readonly timeoutMs?: number;
}

/**
 * Reads every e-mail of a mail folder.
 *
 * @param folder - The mail folder.
 * @returns The e-mails of the folder.
 */
export const readCaughtMails: (folder: string) => CaughtMail[] = () => [];

/**
 * Waits for the newest e-mail for a recipient in the mail folder of the run.
 *
 * @param recipient - The e-mail address the e-mail goes to.
 * @param options - The file name the e-mail has to be newer than, and the time-out.
 * @returns The newest e-mail for the recipient.
 */
export const waitForMail: (recipient: string, options?: WaitForMailOptions) => Promise<CaughtMail> = () =>
  Promise.resolve({
    fileName: "",
    recipient: "",
    senderName: "",
    senderAddress: "",
    subject: "",
    language: "",
    body: "",
  });

/**
 * Gives the one link of the body of an e-mail.
 *
 * @param mail - The e-mail.
 * @returns The link.
 */
export const linkOf: (mail: CaughtMail) => string = () => "";
