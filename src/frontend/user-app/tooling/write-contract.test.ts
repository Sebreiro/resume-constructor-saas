import { existsSync, mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from "node:fs";
import { createServer } from "node:http";
import type { Server } from "node:http";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { fileURLToPath } from "node:url";
import { afterEach, expect, test } from "vitest";
import { runCommand, runFormatCheck } from "./proof-runner.ts";
import { contractCopyPath, documentPath, writeContract } from "./write-contract.ts";

const appDirectory = fileURLToPath(new URL("..", import.meta.url));

/**
 * What the test backend answers at the address of the document.
 */
interface Answer {
  readonly status: number;
  readonly body: string;
}

const servedDocument = {
  openapi: "3.1.1",
  info: { title: "Test API", version: "1.0.0" },
  paths: {
    "/api/things": {
      get: {
        tags: ["things"],
        operationId: "getThings",
        responses: {
          "200": {
            description: "OK",
            content: { "application/json": { schema: { $ref: "#/components/schemas/ThingResponseDto" } } },
          },
        },
      },
    },
  },
  components: {
    schemas: {
      ThingResponseDto: {
        required: ["kind"],
        type: "object",
        properties: { kind: { enum: ["First", "Second"], type: "string" }, note: { type: ["null", "string"] } },
      },
    },
  },
  tags: [{ name: "things" }],
} as const;

const servers: Server[] = [];
const temporaryFolders: string[] = [];

/**
 * Starts an HTTP server on a free loopback port that plays the backend: it gives the answer at the address of the
 * document and 404 at every other address.
 *
 * @param answer - The status and the body served at the address of the document.
 * @returns The base address of the server.
 */
const startBackend = async (answer: Answer): Promise<string> => {
  const server = createServer((request, response) => {
    if (request.url !== documentPath) {
      response.writeHead(404, { "content-type": "text/plain" });
      response.end(`no document at ${request.url ?? ""}`);
      return;
    }
    response.writeHead(answer.status, { "content-type": "application/json" });
    response.end(answer.body);
  });
  await new Promise<void>((resolve) => {
    server.listen(0, "127.0.0.1", resolve);
  });
  servers.push(server);
  const address = server.address();
  if (address === null || typeof address === "string") {
    throw new Error("The test backend has no TCP address.");
  }
  return `http://127.0.0.1:${String(address.port)}`;
};

const stopBackends = async (): Promise<void> => {
  await Promise.all(
    servers.splice(0).map(
      (server) =>
        new Promise<void>((resolve) => {
          server.close(() => {
            resolve();
          });
          server.closeAllConnections();
        }),
    ),
  );
};

/**
 * Gives a loopback address that nothing listens on: the address of a test backend that was started and stopped.
 *
 * @returns The base address.
 */
const unusedAddress = async (): Promise<string> => {
  const address = await startBackend({ status: 200, body: "" });
  await stopBackends();
  return address;
};

const newAppFolder = (): string => {
  const folder = mkdtempSync(join(tmpdir(), "write-contract-"));
  temporaryFolders.push(folder);
  return folder;
};

const copyIn = (appFolder: string): string => join(appFolder, contractCopyPath);

afterEach(async () => {
  await stopBackends();
  for (const folder of temporaryFolders.splice(0)) {
    rmSync(folder, { recursive: true, force: true });
  }
});

test("a served OpenAPI 3.1 document is written to contract/api.json in the layout Prettier accepts", async () => {
  const served = JSON.stringify(servedDocument);
  const baseAddress = await startBackend({ status: 200, body: served });
  const appFolder = newAppFolder();

  const problems = await writeContract(baseAddress, appFolder);

  expect(problems).toEqual([]);
  expect(contractCopyPath).toBe("contract/api.json");
  const written = readFileSync(copyIn(appFolder), "utf8");
  expect(JSON.parse(written)).toEqual(servedDocument);
  expect(written).not.toBe(served);
  expect(written.endsWith("}\n")).toBe(true);
  expect(written).not.toContain("\r");
  expect(await runFormatCheck(copyIn(appFolder))).toEqual({ formatted: true, expected: written });
});

test("a written copy replaces the copy of an earlier run", async () => {
  const baseAddress = await startBackend({ status: 200, body: JSON.stringify(servedDocument, null, 4) });
  const appFolder = newAppFolder();
  mkdirSync(join(appFolder, "contract"));
  writeFileSync(copyIn(appFolder), '{ "openapi": "3.1.1", "paths": {} }\n');

  expect(await writeContract(baseAddress, appFolder)).toEqual([]);

  expect(JSON.parse(readFileSync(copyIn(appFolder), "utf8"))).toEqual(servedDocument);
  expect((await runFormatCheck(copyIn(appFolder))).formatted).toBe(true);
});

test("an answer that is not JSON writes nothing and is reported", async () => {
  const baseAddress = await startBackend({ status: 200, body: "<!doctype html><title>Not the document</title>" });
  const appFolder = newAppFolder();

  expect(await writeContract(baseAddress, appFolder)).toEqual([
    `${baseAddress}${documentPath} did not answer with JSON; nothing was written`,
  ]);
  expect(existsSync(join(appFolder, "contract"))).toBe(false);
});

test.each([
  ["3.0.3", '{ "openapi": "3.0.3", "paths": {} }', 'its "openapi" member is "3.0.3"'],
  ["3.10.0", '{ "openapi": "3.10.0", "paths": {} }', 'its "openapi" member is "3.10.0"'],
  ["a number", '{ "openapi": 3.1, "paths": {} }', 'its "openapi" member is 3.1'],
  ["no version", '{ "swagger": "2.0", "paths": {} }', 'it has no "openapi" member'],
  ["an array", '[{ "openapi": "3.1.1" }]', 'it has no "openapi" member'],
  ["null", "null", 'it has no "openapi" member'],
])("an answer with %s is not an OpenAPI 3.1 document, writes nothing and is reported", async (_name, body, reason) => {
  const baseAddress = await startBackend({ status: 200, body });
  const appFolder = newAppFolder();

  expect(await writeContract(baseAddress, appFolder)).toEqual([
    `${baseAddress}${documentPath} did not answer with an OpenAPI 3.1 document: ${reason}; nothing was written`,
  ]);
  expect(existsSync(join(appFolder, "contract"))).toBe(false);
});

test("an address that does not answer writes nothing and names the backend that must run there", async () => {
  const baseAddress = await unusedAddress();
  const appFolder = newAppFolder();

  expect(await writeContract(baseAddress, appFolder)).toEqual([
    `${baseAddress}${documentPath} did not answer; the backend must run in the Development environment at ` +
      `${baseAddress}; nothing was written`,
  ]);
  expect(existsSync(join(appFolder, "contract"))).toBe(false);
});

test("an answer with a status other than 200 writes nothing, reports the status and keeps the old copy", async () => {
  const baseAddress = await startBackend({ status: 404, body: JSON.stringify(servedDocument) });
  const appFolder = newAppFolder();
  const oldCopy = '{ "openapi": "3.1.1", "paths": {} }\n';
  mkdirSync(join(appFolder, "contract"));
  writeFileSync(copyIn(appFolder), oldCopy);

  expect(await writeContract(baseAddress, appFolder)).toEqual([
    `${baseAddress}${documentPath} answered with status 404, not 200; the backend serves the document only in the ` +
      "Development environment; nothing was written",
  ]);
  expect(readFileSync(copyIn(appFolder), "utf8")).toBe(oldCopy);
});

test("a base address that is not an address writes nothing and is reported", async () => {
  const appFolder = newAppFolder();

  expect(await writeContract("not an address", appFolder)).toEqual([
    '"not an address" is not a base address such as http://localhost:5080; nothing was written',
  ]);
  expect(existsSync(join(appFolder, "contract"))).toBe(false);
});

test("the script prints the problem and ends with exit code 1 when the address does not answer", async () => {
  const baseAddress = await unusedAddress();

  const result = runCommand(
    process.execPath,
    [join(appDirectory, "tooling", "write-contract.ts"), baseAddress],
    appDirectory,
  );

  expect(result.stderr).toContain(`${baseAddress}${documentPath} did not answer`);
  expect(result.stderr).toContain("Contract copy failed with 1 problem(s).");
  expect(result.exitCode).toBe(1);
});
