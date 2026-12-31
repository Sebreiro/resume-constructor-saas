import { existsSync, readFileSync, readdirSync } from "node:fs";
import { join } from "node:path";
import { setTimeout as delay } from "node:timers/promises";
import { runMailFolder } from "./mail-folder.ts";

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
  /** How long the wait lasts at most, in milliseconds; 15 seconds when it is left out. */
  readonly timeoutMs?: number;
}

const fileExtension = ".txt";
const headerEnd = "\n\n";
const headerNames = ["To", "From", "Subject", "Language"] as const;
const senderForm = /^(?<name>.*) <(?<address>[^<>]*)>$/u;
const linkForm = /https?:\/\/\S+/gu;
const defaultTimeoutMs = 15_000;
const pollIntervalMs = 50;

const notAnEmail = (file: string): Error =>
  new Error(
    `The file ${file} is not an e-mail of the local mail catcher: it must start with the lines To, From, Subject ` +
      "and Language and one empty line.",
  );

/**
 * Splits the text of an e-mail file into the values of its four header lines and its body.
 *
 * @param text - The text of the file.
 * @param file - The path of the file, for the error.
 * @returns The values of `To`, `From`, `Subject` and `Language` in that order, and the body.
 */
const splitMail = (text: string, file: string): { values: string[]; body: string } => {
  const end = text.indexOf(headerEnd);
  const lines = end < 0 ? [] : text.slice(0, end).split("\n");
  if (lines.length !== headerNames.length) {
    throw notAnEmail(file);
  }
  const values = headerNames.map((name, index) => {
    const start = `${name}: `;
    const line = lines[index] ?? "";
    if (!line.startsWith(start)) {
      throw notAnEmail(file);
    }
    return line.slice(start.length);
  });
  return { values, body: text.slice(end + headerEnd.length) };
};

const readMail = (folder: string, fileName: string): CaughtMail => {
  const file = join(folder, fileName);
  const { values, body } = splitMail(readFileSync(file, "utf8"), file);
  const [recipient = "", sender = "", subject = "", language = ""] = values;
  const senderParts = senderForm.exec(sender)?.groups;
  if (senderParts === undefined) {
    throw notAnEmail(file);
  }
  return {
    fileName,
    recipient,
    senderName: senderParts["name"] ?? "",
    senderAddress: senderParts["address"] ?? "",
    subject,
    language,
    body,
  };
};

/**
 * Reads every e-mail of a mail folder. An e-mail is one file the local mail catcher of the backend wrote: the header
 * lines `To`, `From`, `Subject` and `Language`, an empty line and the body. Only files that end in `.txt` are read:
 * the catcher writes a file under a name that ends in `.part` and renames it, so a `.txt` file is always whole.
 *
 * @param folder - The mail folder.
 * @returns The e-mails of the folder in the order of their file names, which is the sending order; none when the
 *   folder does not exist.
 * @throws When a `.txt` file of the folder is not an e-mail of the catcher; the error names the file.
 */
export const readCaughtMails = (folder: string): CaughtMail[] => {
  if (!existsSync(folder)) {
    return [];
  }
  return readdirSync(folder)
    .filter((fileName) => fileName.endsWith(fileExtension))
    .sort()
    .map((fileName) => readMail(folder, fileName));
};

/**
 * Waits until the mail folder of the run holds an e-mail for a recipient, and gives the newest one. It looks every
 * 50 ms. The backend sends an e-mail a moment after the request that asked for it, so a test waits; a missing e-mail
 * fails the test after the time-out and never hangs it.
 *
 * @param recipient - The e-mail address the e-mail goes to, exactly as it was sent.
 * @param options - The file name the e-mail has to be newer than, and the time-out.
 * @returns The newest e-mail for the recipient.
 * @throws When the time-out ends first; the error names the recipient and the folder.
 */
export const waitForMail = async (recipient: string, options: WaitForMailOptions = {}): Promise<CaughtMail> => {
  const folder = runMailFolder();
  const { newerThan, timeoutMs = defaultTimeoutMs } = options;
  const deadline = Date.now() + timeoutMs;
  for (;;) {
    const newest = readCaughtMails(folder)
      .filter((mail) => mail.recipient === recipient && (newerThan === undefined || mail.fileName > newerThan))
      .at(-1);
    if (newest !== undefined) {
      return newest;
    }
    if (Date.now() >= deadline) {
      const newer = newerThan === undefined ? "" : ` newer than ${newerThan}`;
      throw new Error(
        `No e-mail for ${recipient}${newer} was caught in the folder ${folder} within ${String(timeoutMs)} ms.`,
      );
    }
    await delay(pollIntervalMs);
  }
};

/**
 * Gives the one link of the body of an e-mail: the address that starts with `http` and ends before the next white
 * space, with its fragment.
 *
 * @param mail - The e-mail.
 * @returns The link.
 * @throws When the body holds no link or more than one; the error names the subject and the number of links.
 */
export const linkOf = (mail: CaughtMail): string => {
  const links = mail.body.match(linkForm) ?? [];
  const [link] = links;
  if (link === undefined || links.length !== 1) {
    throw new Error(`The e-mail "${mail.subject}" holds ${String(links.length)} links, not one.`);
  }
  return link;
};
