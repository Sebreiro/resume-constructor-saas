import {
  appendFileSync,
  cpSync,
  mkdirSync,
  mkdtempSync,
  readFileSync,
  rmSync,
  symlinkSync,
  writeFileSync,
} from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { fileURLToPath } from "node:url";
import { afterEach, expect, test } from "vitest";
import { type CommandResult, runCommand } from "../proof-runner.ts";

const appDirectory = fileURLToPath(new URL("../..", import.meta.url));
const generateTimeout = 180_000;
const temporaryFolders: string[] = [];

const generatedCopyPaths = [
  "contract",
  "orval.config.ts",
  "src/api/generated",
  "src/api/http-client.ts",
  "src/api/transport.ts",
  "src/api/errors.ts",
  "public-dev",
  "package.json",
  ".prettierrc.json",
];

const temporaryFolder = (prefix: string): string => {
  const folder = mkdtempSync(join(tmpdir(), prefix));
  temporaryFolders.push(folder);
  return folder;
};

const runScript = (script: string, root: string): CommandResult =>
  runCommand(process.execPath, [join(appDirectory, "tooling", script), root], appDirectory);

const outputOf = (result: CommandResult): string => `${result.stdout}\n${result.stderr}`;

const git = (args: readonly string[], cwd: string): void => {
  const result = runCommand("git", args, cwd);
  if (result.exitCode !== 0) {
    throw new Error(`git ${args.join(" ")} failed: ${result.stderr}`);
  }
};

const commitAll = (folder: string, message: string): void => {
  git(["add", "-A"], folder);
  git(
    [
      "-c",
      "user.name=Proof",
      "-c",
      "user.email=proof@example.invalid",
      "-c",
      "commit.gpgsign=false",
      "commit",
      "-q",
      "--no-verify",
      "-m",
      message,
    ],
    folder,
  );
};

const generatedCopy = (): string => {
  const folder = temporaryFolder("user-app-generated-");
  for (const path of generatedCopyPaths) {
    cpSync(join(appDirectory, path), join(folder, path), { recursive: true });
  }
  symlinkSync(join(appDirectory, "node_modules"), join(folder, "node_modules"), "dir");
  writeFileSync(join(folder, ".gitignore"), "node_modules\n");
  git(["init", "-q"], folder);
  commitAll(folder, "Committed generated output");
  return folder;
};

const distFolder = (files: Readonly<Record<string, string>>): string => {
  const folder = temporaryFolder("user-app-dist-");
  for (const [path, text] of Object.entries(files)) {
    const file = join(folder, "dist", path);
    mkdirSync(join(file, ".."), { recursive: true });
    writeFileSync(file, text);
  }
  return folder;
};

afterEach(() => {
  for (const folder of temporaryFolders.splice(0)) {
    rmSync(folder, { recursive: true, force: true });
  }
});

test(
  "generate:check passes on an unchanged copy of the generated client",
  () => {
    const result = runScript("check-generated.ts", generatedCopy());

    expect(outputOf(result)).toContain("Generated-code check passed");
    expect(result.exitCode).toBe(0);
  },
  generateTimeout,
);

test(
  "generate:check reports an uncommitted hand edit to a generated file with its path",
  () => {
    const folder = generatedCopy();
    appendFileSync(join(folder, "src/api/generated/model/service-readiness.zod.ts"), "export const handEdit = 1;\n");

    const result = runScript("check-generated.ts", folder);

    expect(result.exitCode).toBe(1);
    expect(outputOf(result)).toContain("src/api/generated/model/service-readiness.zod.ts");
  },
  generateTimeout,
);

test(
  "generate:check reports a committed hand edit to a generated file with its path",
  () => {
    const folder = generatedCopy();
    appendFileSync(
      join(folder, "src/api/generated/endpoints/service-status/service-status.ts"),
      "export const handEdit = 1;\n",
    );
    commitAll(folder, "Hand edit to a generated file");

    const result = runScript("check-generated.ts", folder);

    expect(result.exitCode).toBe(1);
    expect(outputOf(result)).toContain("src/api/generated/endpoints/service-status/service-status.ts");
  },
  generateTimeout,
);

test(
  "generate:check reports a contract change without regeneration",
  () => {
    const folder = generatedCopy();
    const contractPath = join(folder, "contract/api.json");
    const contract = JSON.parse(readFileSync(contractPath, "utf8")) as {
      components: { schemas: { ServiceStatusResponseDto: { properties: Record<string, unknown> } } };
    };
    contract.components.schemas.ServiceStatusResponseDto.properties["note"] = { type: "string" };
    writeFileSync(contractPath, `${JSON.stringify(contract, null, 2)}\n`);
    commitAll(folder, "Contract change without regeneration");

    const result = runScript("check-generated.ts", folder);

    expect(result.exitCode).toBe(1);
    expect(outputOf(result)).toContain("src/api/generated/model/service-status-response-dto.zod.ts");
  },
  generateTimeout,
);

test("check:dist passes on a clean bundle", () => {
  const result = runScript(
    "check-dist.ts",
    distFolder({ "index.html": "<!doctype html><title>App</title>", "assets/index.js": "console.log('app');\n" }),
  );

  expect(outputOf(result)).toContain("Production bundle check passed");
  expect(result.exitCode).toBe(0);
});

test("check:dist reports a mock marker in the bundle with the file and the marker", () => {
  const result = runScript(
    "check-dist.ts",
    distFolder({
      "index.html": "<!doctype html><title>App</title>",
      "assets/mocks-a1b2.js": "const worker = setupWorker(...handlers);\n",
    }),
  );

  expect(result.exitCode).toBe(1);
  expect(outputOf(result)).toContain('dist/assets/mocks-a1b2.js holds the mock marker "setupWorker"');
});

test("check:dist reports a missing dist folder", () => {
  const result = runScript("check-dist.ts", temporaryFolder("user-app-no-dist-"));

  expect(result.exitCode).toBe(1);
  expect(outputOf(result)).toContain("dist/ is missing");
});

test("check:dist reports an empty dist folder", () => {
  const folder = temporaryFolder("user-app-empty-dist-");
  mkdirSync(join(folder, "dist"));

  const result = runScript("check-dist.ts", folder);

  expect(result.exitCode).toBe(1);
  expect(outputOf(result)).toContain("dist/ holds no files");
});

test("check:no-backend-calls reports the known-bad sample with its file", () => {
  const result = runScript("check-no-backend-calls.ts", join(appDirectory, "proofs/no-backend-calls/known-bad"));

  expect(result.exitCode).toBe(1);
  expect(outputOf(result)).toContain("src/backend-status.ts names the backend monitoring route");
});

test("check:no-backend-calls passes on the clean sample", () => {
  const result = runScript("check-no-backend-calls.ts", join(appDirectory, "proofs/no-backend-calls/clean"));

  expect(outputOf(result)).toContain("Backend-call check passed");
  expect(result.exitCode).toBe(0);
});

test("check:no-backend-calls passes on the real app", () => {
  const result = runScript("check-no-backend-calls.ts", appDirectory);

  expect(outputOf(result)).toContain("Backend-call check passed");
  expect(result.exitCode).toBe(0);
});
