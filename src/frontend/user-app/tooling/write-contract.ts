/**
 * The address of the OpenAPI document on the backend.
 */
export const documentPath = "/openapi/v1.json";

/**
 * The committed copy of the document, relative to the app folder.
 */
export const contractCopyPath = "contract/api.json";

/**
 * Writes the OpenAPI document that a running backend serves into the contract copy of an app folder.
 *
 * @param baseAddress - The base address of the backend.
 * @param appFolder - The app folder that holds `contract/`.
 * @returns One message per problem; an empty list when the copy was written.
 */
export const writeContract = async (baseAddress: string, appFolder: string): Promise<readonly string[]> =>
  Promise.resolve([`the copy of ${baseAddress}${documentPath} into ${appFolder} is not written yet`]);
