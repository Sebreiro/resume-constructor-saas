import { DocumentScreen, useDocumentProps } from "./document-screen";

/**
 * The terms page at `/terms`: the document page with the texts of the terms and the version name of the terms that
 * the sign-up request carries. The texts are a draft, which the draft note on the page says.
 *
 * @returns The document page of the terms.
 */
export const TermsScreen = () => <DocumentScreen {...useDocumentProps("terms")} />;
