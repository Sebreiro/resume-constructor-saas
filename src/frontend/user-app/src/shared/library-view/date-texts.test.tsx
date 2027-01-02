import { expect, test } from "vitest";
import { render, renderHook } from "vitest-browser-react";
import { I18nProvider, setLanguage } from "@/shared/i18n";
import type { Language } from "@/shared/i18n";
import { useDateTexts } from "./date-texts";
import { joinPartialDate } from "./partial-date";

/**
 * The props of {@link RoleDates}.
 */
interface RoleDatesProps {
  /** The stored start. */
  readonly start: string;

  /** The stored end. */
  readonly end: string | null | undefined;
}

/**
 * Shows the dates of a role, as the page does.
 */
const RoleDates = ({ start, end }: RoleDatesProps) => {
  const { rangeText } = useDateTexts();
  return <p>{rangeText(start, end)}</p>;
};

/**
 * Renders the dates of a role in a language.
 *
 * @param language - The language.
 * @param dates - The stored dates.
 * @returns The paragraph with the dates.
 */
const renderDates = async (language: Language, dates: RoleDatesProps) => {
  await setLanguage(language);
  const screen = await render(
    <I18nProvider>
      <RoleDates {...dates} />
    </I18nProvider>,
  );
  return screen.getByRole("paragraph");
};

test.for([
  ["en", "2021-03", undefined, "March 2021 – present"],
  ["en", "2021-03", null, "March 2021 – present"],
  ["en", "2021", undefined, "2021 – present"],
  ["en", "2019-12", "2021-03", "December 2019 – March 2021"],
  ["en", "2019-12", "2021", "December 2019 – 2021"],
  ["en", "2019", "2021-03", "2019 – March 2021"],
  ["en", "2019", "2021", "2019 – 2021"],
  ["es", "2021-03", undefined, "marzo de 2021 – actualidad"],
  ["es", "2021", null, "2021 – actualidad"],
  ["es", "2019-12", "2021-03", "diciembre de 2019 – marzo de 2021"],
  ["es", "2019-12", "2021", "diciembre de 2019 – 2021"],
  ["es", "2019", "2021-03", "2019 – marzo de 2021"],
  ["es", "2019", "2021", "2019 – 2021"],
] as const)("in %s a role from %s to %s is shown as “%s %s”", async ([language, start, end, expected]) => {
  const dates = await renderDates(language, { start, end });

  await expect.element(dates).toHaveTextContent(expected);
  expect(dates.element().textContent).toBe(expected);
});

const months = {
  en: "January February March April May June July August September October November December",
  es: "enero febrero marzo abril mayo junio julio agosto septiembre octubre noviembre diciembre",
} as const;

test.for(["en", "es"] as const)("each month has its name in %s", async (language) => {
  await setLanguage(language);
  const { result } = await renderHook(useDateTexts, { wrapper: I18nProvider });
  const shown = Array.from({ length: 12 }, (_, index) =>
    result.current.dateText(joinPartialDate("2021", String(index + 1).padStart(2, "0"))),
  );

  expect(shown).toEqual(months[language].split(" ").map((name) => `${name}${language === "en" ? "" : " de"} 2021`));
});

test("the dates follow a language change", async () => {
  const dates = await renderDates("en", { start: "2021-03", end: undefined });

  await setLanguage("es");

  await expect.element(dates).toHaveTextContent("marzo de 2021 – actualidad");
});

test("a stored text that is no date is shown as it is", async () => {
  const dates = await renderDates("en", { start: "spring 2021", end: "2022-13" });

  await expect.element(dates).toHaveTextContent("spring 2021 – 2022-13");
});

test.for([
  ["en", "2012", "2016-06", "2012 – June 2016"],
  ["en", "2021", undefined, "2021 – present"],
  ["en", undefined, "2016-06", "June 2016"],
  ["en", null, "2016", "2016"],
  ["en", undefined, null, undefined],
  ["es", "2012", "2016-06", "2012 – junio de 2016"],
  ["es", "2021", null, "2021 – actualidad"],
  ["es", null, "2016-06", "junio de 2016"],
  ["es", null, undefined, undefined],
] as const)("in %s dates that may be missing, %s and %s, are “%s”", async ([language, start, end, expected]) => {
  await setLanguage(language);
  const { result } = await renderHook(useDateTexts, { wrapper: I18nProvider });

  expect(result.current.rangeText(start, end)).toBe(expected);
});

test.for([
  ["en", "Issued March 2024", "Valid until 2027"],
  ["es", "Emitida en marzo de 2024", "Válida hasta 2027"],
] as const)("in %s the two dates of a certification are “%s” and “%s”", async ([language, issued, validUntil]) => {
  await setLanguage(language);
  const { result } = await renderHook(useDateTexts, { wrapper: I18nProvider });

  expect([result.current.issuedText("2024-03"), result.current.validUntilText("2027")]).toEqual([issued, validUntil]);
});
