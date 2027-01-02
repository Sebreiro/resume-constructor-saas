import { expect, test } from "vitest";
import { page } from "vitest/browser";
import { setLanguage } from "@/shared/i18n";
import { renderResumes, testResume } from "./resumes-test-page";

/**
 * Writes a moment as a server in another time zone would: the same moment, with another day and hour in its text.
 *
 * @param moment - The moment.
 * @param hours - How far the clock of that time zone is ahead of Greenwich, from -12 to -10.
 * @returns The text.
 */
const writtenAt = (moment: Date, hours: number): string =>
  new Date(moment.getTime() + hours * 3_600_000).toISOString().replace("Z", `${String(hours)}:00`);

test.for([
  { language: "en", texts: ["Made on January 2, 2027, 00:05", "Made on December 31, 2026, 17:40"] },
  { language: "es", texts: ["Creado el 2 de enero de 2027, 00:05", "Creado el 31 de diciembre de 2026, 17:40"] },
] as const)("the moment of a resume is that of the browser in $language", async ({ language, texts }) => {
  await setLanguage(language);

  await renderResumes({
    resumes: [
      testResume(1, { name: "Just after midnight", createdAt: writtenAt(new Date(2027, 0, 2, 0, 5), -12) }),
      testResume(2, { name: "Last year", createdAt: new Date(2026, 11, 31, 17, 40).toISOString() }),
    ],
  });

  for (const text of texts) {
    await expect.element(page.getByText(text, { exact: true })).toBeVisible();
  }
});

test("midnight is the hour 00 and not 24", async () => {
  await renderResumes({
    resumes: [testResume(1, { name: "Midnight", createdAt: new Date(2027, 4, 9).toISOString() })],
  });

  await expect.element(page.getByText("Made on May 9, 2027, 00:00", { exact: true })).toBeVisible();
});
