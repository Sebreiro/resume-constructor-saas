import { mkdirSync, mkdtempSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { setTimeout as delay } from "node:timers/promises";
import { afterEach, expect, test, vi } from "vitest";
import { linkOf, readCaughtMails, waitForMail } from "../e2e/caught-mail.ts";
import type { CaughtMail } from "../e2e/caught-mail.ts";
import { databaseFolderVariable } from "../e2e/database-folder.ts";
import { runMailFolder } from "../e2e/mail-folder.ts";

const senderName = "Resume Constructor";
const senderAddress = "no-reply@resume-constructor.localhost";
const verificationLink = "http://localhost:5174/verify-email#id=0d6f8a52&token=Q2ZESjhB-x_9";

/**
 * The file names of three e-mails in the form the mail catcher gives them: the time of its clock, a hyphen and an id.
 * They sort in sending order.
 */
const fileNames = {
  first: "20261231T1200000000000-00000000000000000000000000000001.txt",
  second: "20261231T1200010000000-00000000000000000000000000000002.txt",
  third: "20261231T1200020000000-00000000000000000000000000000003.txt",
} as const;

/**
 * The values of an e-mail a test writes. A value a test leaves out gets a default.
 */
interface MailValues {
  readonly recipient: string;
  readonly subject?: string;
  readonly language?: string;
  readonly body?: string;
}

const temporaryFolders: string[] = [];

const newTempFolder = (): string => {
  const folder = mkdtempSync(join(tmpdir(), "e2e-caught-mail-"));
  temporaryFolders.push(folder);
  return folder;
};

/**
 * Writes one e-mail into a folder as the mail catcher does: the header lines `To`, `From`, `Subject` and `Language`,
 * each ended by a line feed, an empty line and the body, as UTF-8 without a byte order mark.
 *
 * @param folder - The mail folder.
 * @param fileName - The name of the file.
 * @param values - The values of the e-mail.
 */
const writeMail = (folder: string, fileName: string, values: MailValues): void => {
  const headers = [
    `To: ${values.recipient}`,
    `From: ${senderName} <${senderAddress}>`,
    `Subject: ${values.subject ?? "Verify your e-mail address"}`,
    `Language: ${values.language ?? "en"}`,
  ];
  writeFileSync(join(folder, fileName), `${headers.join("\n")}\n\n${values.body ?? "A body."}`, "utf8");
};

/**
 * Makes the folders of a run in a new temp folder and makes them the folders of this process, as a Playwright worker
 * inherits them from the process that started the run.
 *
 * @returns The mail folder of the run, which exists.
 */
const newRunMailFolder = (): string => {
  const runFolder = newTempFolder();
  vi.stubEnv(databaseFolderVariable, runFolder);
  const mailFolder = join(runFolder, "mail");
  mkdirSync(mailFolder);
  return mailFolder;
};

afterEach(() => {
  vi.unstubAllEnvs();
  for (const folder of temporaryFolders.splice(0)) {
    rmSync(folder, { recursive: true, force: true });
  }
});

test("a caught e-mail is read with its headers and its body", () => {
  const folder = newTempFolder();
  writeMail(folder, fileNames.first, {
    recipient: "ana@example.test",
    subject: "Verifica tu correo electrónico",
    language: "es",
    body: `Abre este enlace:\n${verificationLink}\n`,
  });

  const expected: CaughtMail = {
    fileName: fileNames.first,
    recipient: "ana@example.test",
    senderName,
    senderAddress,
    subject: "Verifica tu correo electrónico",
    language: "es",
    body: `Abre este enlace:\n${verificationLink}\n`,
  };
  expect(readCaughtMails(folder)).toEqual([expected]);
});

test("a body with empty lines is kept whole", () => {
  const folder = newTempFolder();
  const body = `Open this link.\n\n${verificationLink}\n\nThe link works for a limited time.\n\n`;
  writeMail(folder, fileNames.first, { recipient: "ana@example.test", body });

  expect(readCaughtMails(folder).map((mail) => mail.body)).toEqual([body]);
});

test("the newest e-mail for a recipient wins", async () => {
  const folder = newRunMailFolder();
  writeMail(folder, fileNames.second, { recipient: "ana@example.test", subject: "Second" });
  writeMail(folder, fileNames.first, { recipient: "ana@example.test", subject: "First" });

  const mail = await waitForMail("ana@example.test");

  expect(mail).toMatchObject({ fileName: fileNames.second, subject: "Second" });
});

test("only an e-mail newer than the given file name is returned", async () => {
  const folder = newRunMailFolder();
  writeMail(folder, fileNames.first, { recipient: "ana@example.test", subject: "First" });
  writeMail(folder, fileNames.second, { recipient: "ana@example.test", subject: "Second" });

  const newer = await waitForMail("ana@example.test", { newerThan: fileNames.first });
  const none = waitForMail("ana@example.test", { newerThan: fileNames.second, timeoutMs: 150 });

  expect(newer).toMatchObject({ fileName: fileNames.second, subject: "Second" });
  await expect(none).rejects.toThrow(`No e-mail for ana@example.test newer than ${fileNames.second} was caught`);
});

test("an e-mail that is caught during the wait is returned", async () => {
  const folder = newRunMailFolder();

  const waiting = waitForMail("ana@example.test");
  await delay(120);
  writeMail(folder, fileNames.first, { recipient: "ana@example.test", subject: "Late" });

  expect(await waiting).toMatchObject({ fileName: fileNames.first, subject: "Late" });
});

test("an e-mail for another recipient is not returned", async () => {
  const folder = newRunMailFolder();
  writeMail(folder, fileNames.first, { recipient: "ana@example.test", subject: "For Ana" });
  writeMail(folder, fileNames.second, { recipient: "ben@example.test", subject: "For Ben" });

  const forAna = await waitForMail("ana@example.test");
  const forCarl = waitForMail("carl@example.test", { timeoutMs: 150 });

  expect(forAna).toMatchObject({ fileName: fileNames.first, subject: "For Ana" });
  await expect(forCarl).rejects.toThrow(`No e-mail for carl@example.test was caught in the folder ${folder}`);
});

test("a file that ends in .part is ignored", () => {
  const folder = newTempFolder();
  writeMail(folder, fileNames.first, { recipient: "ana@example.test" });
  writeFileSync(join(folder, `${fileNames.second}.part`), "To: ana@example.test\nFrom: half a fi", "utf8");

  expect(readCaughtMails(folder).map((mail) => mail.fileName)).toEqual([fileNames.first]);
});

test("the link of a body is found", () => {
  const folder = newTempFolder();
  writeMail(folder, fileNames.first, {
    recipient: "ana@example.test",
    body: `Open this link to verify your address:\n${verificationLink}\nThe link works for a limited time.\n`,
  });

  expect(readCaughtMails(folder).map((mail) => linkOf(mail))).toEqual([verificationLink]);
});

test("a body without exactly one link has no link to follow", () => {
  const folder = newTempFolder();
  writeMail(folder, fileNames.first, { recipient: "ana@example.test", subject: "None", body: "No link." });
  writeMail(folder, fileNames.second, {
    recipient: "ana@example.test",
    subject: "Two",
    body: "Sign in:\nhttp://localhost:5174/sign-in\nOr:\nhttp://localhost:5174/forgot-password\n",
  });

  const mails = readCaughtMails(folder);

  expect(mails.map((mail) => mail.subject)).toEqual(["None", "Two"]);
  expect(() => mails.slice(0, 1).map((mail) => linkOf(mail))).toThrow('The e-mail "None" holds 0 links');
  expect(() => mails.slice(1).map((mail) => linkOf(mail))).toThrow('The e-mail "Two" holds 2 links');
});

test("a file that is not an e-mail of the catcher fails the read and is named", () => {
  const folder = newTempFolder();
  writeFileSync(join(folder, fileNames.third), "To: ana@example.test\nSubject: no sender\n\nA body.", "utf8");

  expect(() => readCaughtMails(folder)).toThrow(fileNames.third);
});

test("a missing folder reads as no e-mail", () => {
  expect(readCaughtMails(join(newTempFolder(), "mail"))).toEqual([]);
});

test("the mail folder of a run sits inside its database folder", () => {
  const runFolder = newTempFolder();
  vi.stubEnv(databaseFolderVariable, runFolder);

  expect(runMailFolder()).toBe(join(runFolder, "mail"));
});
