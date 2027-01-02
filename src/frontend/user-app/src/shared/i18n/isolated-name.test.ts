import { expect, test } from "vitest";
import { isolatedName } from "./isolated-name";

test.for(["Ada", "شهادة!", "<b>Ada</b> & Co", " two  spaces ", ""])(
  "puts the name %j between the two signs and changes nothing in it",
  (name) => {
    const isolated = isolatedName(name);

    expect([isolated.codePointAt(0), isolated.codePointAt(isolated.length - 1)]).toEqual([0x2068, 0x2069]);
    expect(isolated.slice(1, -1)).toBe(name);
  },
);
