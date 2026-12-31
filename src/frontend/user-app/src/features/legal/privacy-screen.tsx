import { DocumentScreen, useDocumentProps } from "./document-screen";

/**
 * The privacy policy page at `/privacy`: the document page with the texts of the privacy policy and the version
 * name of the policy that the sign-up request carries. The texts are a draft, which the draft note on the page says.
 *
 * @returns The document page of the privacy policy.
 */
export const PrivacyScreen = () => <DocumentScreen {...useDocumentProps("privacy")} />;
