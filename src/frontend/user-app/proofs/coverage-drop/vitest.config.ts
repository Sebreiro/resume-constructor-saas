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

// The measured set is the proof's own: the tested module `src/shared/ui/` plus the file no test imports. The run
// proves that the gate fails a set whose lines are below the threshold; it takes only the tests of that module, which
// cover nearly all of its lines, so the untested file is what fails it. It does not depend on the rest of the app, only
// on `src/shared/ui/`, and it stays below 90% while that module has fewer than nine covered lines for each
// line of the untested file. `mergeConfig` joins arrays, so the include list is replaced after the merge.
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
