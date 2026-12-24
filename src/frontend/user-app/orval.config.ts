// A plain object, not orval's defineConfig: orval's type declarations import optional packages that are not
// installed, and the node TypeScript project checks library types (skipLibCheck is false).
const contract = "./contract/fake-api.json";

export default {
  fake: {
    input: { target: contract },
    output: {
      mode: "tags-split",
      target: "./src/api/generated/endpoints",
      schemas: { path: "./src/api/generated/model", type: "zod" },
      client: "react-query",
      httpClient: "fetch",
      namingConvention: "kebab-case",
      formatter: "prettier",
      clean: true,
      indexFiles: false,
      mock: false,
      override: {
        enumGenerationType: "const",
        includeZodSchemaInArguments: true,
        mutator: { path: "./src/api/http-client.ts", name: "httpClient" },
        fetch: { runtimeValidation: true, includeHttpResponseReturnType: false },
        zod: { variant: "mini", version: 4 },
        query: { signal: true, shouldExportKeys: true },
      },
    },
  },
  fakeMocks: {
    input: { target: contract },
    output: {
      mode: "tags-split",
      target: "./src/api/generated/mocks",
      schemas: { path: "./src/api/generated/mocks/model", type: "typescript" },
      client: "fetch",
      httpClient: "fetch",
      namingConvention: "kebab-case",
      formatter: "prettier",
      clean: true,
      indexFiles: false,
      mock: { generators: [{ type: "msw" }, { type: "faker" }] },
      override: {
        enumGenerationType: "const",
      },
    },
  },
};
