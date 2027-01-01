/**
 * The version name of each document a person accepts at sign-up: the terms and the privacy policy. The sign-up
 * request carries these names and the document pages show them, so a stored acceptance names the text that was on
 * the page. They equal `Documents:TermsVersion` and `Documents:PrivacyVersion` of the backend's settings file, which
 * a tooling test checks. A changed document gets a new name here and there, in one pull request.
 */
export const documentVersions = {
  terms: "2026-12-draft",
  privacy: "2026-12-draft-2",
} as const;
