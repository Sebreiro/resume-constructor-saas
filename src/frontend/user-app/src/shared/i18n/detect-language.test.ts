import { expect, test } from "vitest";
import { detectLanguage } from "./detect-language";

test("a saved Spanish choice wins over a browser list that starts with English", () => {
  expect(detectLanguage("es", ["en", "es"])).toBe("es");
});

test("a saved English choice wins over a browser list that starts with Spanish", () => {
  expect(detectLanguage("en", ["es-MX", "es"])).toBe("en");
});

test("a saved value outside the languages list counts as no saved choice", () => {
  expect(detectLanguage("fr", ["es", "en"])).toBe("es");
  expect(detectLanguage("fr", ["en", "es"])).toBe("en");
  expect(detectLanguage("", ["es"])).toBe("es");
});

test("no saved choice gives the first browser language the app has", () => {
  expect(detectLanguage(null, ["de", "es", "en"])).toBe("es");
});

test("a Spanish region tag before English gives Spanish", () => {
  expect(detectLanguage(null, ["es-MX", "en"])).toBe("es");
});

test("an English region tag before Spanish gives English", () => {
  expect(detectLanguage(null, ["en-GB", "es"])).toBe("en");
});

test("a browser list with no interface language gives English", () => {
  expect(detectLanguage(null, ["pt-BR", "de"])).toBe("en");
});

test("an empty browser list gives English", () => {
  expect(detectLanguage(null, [])).toBe("en");
});

test("upper-case browser tags are accepted", () => {
  expect(detectLanguage(null, ["ES-MX", "en"])).toBe("es");
  expect(detectLanguage(null, ["ES"])).toBe("es");
  expect(detectLanguage(null, ["EN-gb", "es"])).toBe("en");
});

test("a tag that only starts with the letters of a language code is not that language", () => {
  expect(detectLanguage(null, ["est", "eng", "es"])).toBe("es");
});
