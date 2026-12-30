import { fileURLToPath } from "node:url";
import { mergeConfig } from "vitest/config";
import appConfig from "../../vitest.config.ts";

const merged = mergeConfig(appConfig, {
  root: fileURLToPath(new URL("../..", import.meta.url)),
  test: {
    coverage: {
      reportsDirectory: ".vitest/coverage-drop",
    },
  },
});

// The measured set is one small tested module plus the file no test imports, so the result does not depend on how
// much code the app holds. `mergeConfig` joins arrays, so the include list is replaced after the merge.
export default {
  ...merged,
  test: {
    ...merged.test,
    coverage: {
      ...merged.test?.coverage,
      include: ["src/shared/ui/**/*.{ts,tsx}", "proofs/coverage-drop/never-imported.ts"],
    },
  },
};
