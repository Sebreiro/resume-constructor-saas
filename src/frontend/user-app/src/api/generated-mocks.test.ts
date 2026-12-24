import { faker } from "@faker-js/faker";
import { expect, test } from "vitest";
import type { ZodMiniType } from "zod/mini";
import * as sampleMocks from "./generated/mocks/sample/sample.faker";
import { SampleGreetingResponse } from "./generated/model/sample-greeting-response.zod";

const seeds = [1, 2, 3, 17, 42, 1000, 65_535];

const schemaOfMock: Readonly<Record<string, ZodMiniType>> = {
  getGetSampleGreetingResponseMock: SampleGreetingResponse,
};

const mockFactories = Object.entries(sampleMocks).filter(([name]) => name.endsWith("ResponseMock"));

test("every generated mock factory has a schema to check against", () => {
  expect(mockFactories.map(([name]) => name).sort()).toEqual(Object.keys(schemaOfMock).sort());
});

test("every generated mock passes its own Zod schema", () => {
  const failures = mockFactories.flatMap(([name, factory]) =>
    seeds.flatMap((seed) => {
      faker.seed(seed);
      const result = schemaOfMock[name]?.safeParse(factory());
      return result?.success === true ? [] : [`${name} with seed ${String(seed)}`];
    }),
  );

  expect(failures).toEqual([]);
});
