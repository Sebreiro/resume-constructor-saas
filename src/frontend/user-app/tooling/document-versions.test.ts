import { readFileSync } from "node:fs";
import { expect, test } from "vitest";
import { documentVersions } from "../src/shared/legal/document-versions.ts";

/**
 * The settings file of the backend host, which holds the version names the server accepts at sign-up.
 */
const backendSettingsFile = new URL(
  "../../../backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/appsettings.json",
  import.meta.url,
);

/**
 * The part of the backend's settings file this test reads.
 */
interface BackendSettings {
  readonly Documents: {
    readonly TermsVersion: string;
    readonly PrivacyVersion: string;
  };
}

test("the app names the document versions of the backend settings", () => {
  const settings = JSON.parse(readFileSync(backendSettingsFile, "utf8")) as BackendSettings;

  expect(settings.Documents.TermsVersion).toMatch(/\S/);
  expect(settings.Documents.PrivacyVersion).toMatch(/\S/);
  expect(documentVersions.terms).toBe(settings.Documents.TermsVersion);
  expect(documentVersions.privacy).toBe(settings.Documents.PrivacyVersion);
  expect(Object.keys(documentVersions)).toEqual(["terms", "privacy"]);
});
