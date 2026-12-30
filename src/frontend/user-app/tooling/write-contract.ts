import { mkdirSync, writeFileSync } from "node:fs";
import { dirname, join, resolve } from "node:path";
import { fileURLToPath } from "node:url";
import { format, resolveConfig } from "prettier";

const appDirectory = fileURLToPath(new URL("..", import.meta.url));
const prettierConfigPath = join(appDirectory, ".prettierrc.json");

/**
 * The base address of a backend started with its launch profile.
 */
export const defaultBaseAddress = "http://localhost:5080";

/**
 * The address of the OpenAPI document on the backend.
 */
export const documentPath = "/openapi/v1.json";

/**
 * The committed copy of the document, relative to the app folder.
 */
export const contractCopyPath = "contract/api.json";

const answerTimeoutMilliseconds = 30_000;
const nothingWritten = "nothing was written";

/**
 * The text a backend served, or the problem that kept it from being read.
 */
type Served = { readonly text: string } | { readonly problem: string };

const documentAddress = (baseAddress: string): string | undefined => {
  if (!URL.canParse(documentPath, baseAddress)) {
    return undefined;
  }
  const address = new URL(documentPath, baseAddress);
  return address.protocol === "http:" || address.protocol === "https:" ? address.href : undefined;
};

const readServedText = async (address: string, baseAddress: string): Promise<Served> => {
  const unanswered = {
    problem:
      `${address} did not answer; the backend must run in the Development environment at ${baseAddress}; ` +
      nothingWritten,
  };
  const response = await fetch(address, { signal: AbortSignal.timeout(answerTimeoutMilliseconds) }).catch(
    () => undefined,
  );
  if (response === undefined) {
    return unanswered;
  }
  if (response.status !== 200) {
    await response.body?.cancel();
    return {
      problem:
        `${address} answered with status ${String(response.status)}, not 200; the backend serves the document only ` +
        `in the Development environment; ${nothingWritten}`,
    };
  }
  const text = await response.text().catch(() => undefined);
  return text === undefined ? unanswered : { text };
};

const parseJson = (text: string): { readonly value: unknown } | undefined => {
  try {
    return { value: JSON.parse(text) as unknown };
  } catch {
    return undefined;
  }
};

const versionProblem = (document: unknown): string | undefined => {
  if (typeof document !== "object" || document === null || !("openapi" in document)) {
    return 'it has no "openapi" member';
  }
  const version = document.openapi;
  return typeof version === "string" && version.startsWith("3.1.")
    ? undefined
    : `its "openapi" member is ${JSON.stringify(version)}`;
};

/**
 * Writes the OpenAPI document that a running backend serves into the contract copy of an app folder, formatted with
 * the app's Prettier settings. The copy is written only when the backend answers 200 with an OpenAPI 3.1 document.
 *
 * @param baseAddress - The base address of the backend, for example `http://localhost:5080`.
 * @param appFolder - The app folder that holds `contract/`.
 * @returns One message per problem; an empty list when the copy was written.
 */
export const writeContract = async (baseAddress: string, appFolder: string): Promise<readonly string[]> => {
  const address = documentAddress(baseAddress);
  if (address === undefined) {
    return [`${JSON.stringify(baseAddress)} is not a base address such as ${defaultBaseAddress}; ${nothingWritten}`];
  }
  const served = await readServedText(address, baseAddress);
  if ("problem" in served) {
    return [served.problem];
  }
  const document = parseJson(served.text);
  if (document === undefined) {
    return [`${address} did not answer with JSON; ${nothingWritten}`];
  }
  const problem = versionProblem(document.value);
  if (problem !== undefined) {
    return [`${address} did not answer with an OpenAPI 3.1 document: ${problem}; ${nothingWritten}`];
  }
  const target = join(appFolder, contractCopyPath);
  const options = await resolveConfig(target, { config: prettierConfigPath, editorconfig: true });
  const formatted = await format(served.text, { ...options, filepath: target });
  mkdirSync(dirname(target), { recursive: true });
  writeFileSync(target, formatted);
  return [];
};

const runScript = async (baseAddress: string): Promise<number> => {
  const problems = await writeContract(baseAddress, appDirectory);
  for (const problem of problems) {
    console.error(problem);
  }
  if (problems.length > 0) {
    console.error(`Contract copy failed with ${String(problems.length)} problem(s).`);
    return 1;
  }
  console.log(`Contract copy written: ${contractCopyPath} holds the document that ${baseAddress} serves.`);
  return 0;
};

const isEntryPoint = process.argv[1] !== undefined && resolve(process.argv[1]) === fileURLToPath(import.meta.url);

if (isEntryPoint) {
  process.exitCode = await runScript(process.argv[2] ?? defaultBaseAddress);
}
