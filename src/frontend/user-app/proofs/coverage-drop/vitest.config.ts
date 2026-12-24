import { fileURLToPath } from "node:url";
import { mergeConfig } from "vitest/config";
import appConfig from "../../vitest.config.ts";

export default mergeConfig(appConfig, {
  root: fileURLToPath(new URL("../..", import.meta.url)),
  test: {
    coverage: {
      include: ["proofs/coverage-drop/never-imported.ts"],
      reportsDirectory: ".vitest/coverage-drop",
    },
  },
});
