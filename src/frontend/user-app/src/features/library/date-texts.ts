import { useTranslation } from "@/shared/i18n";
import { monthNames, readPartialDate } from "./partial-date";

/**
 * What {@link useDateTexts} gives a part that shows dates.
 */
export interface DateTexts {
  /** Gives the text of one date: the month and the year, or the year alone when the date has no month. */
  readonly dateText: (written: string) => string;

  /** Gives the text of the dates of a role. A role without an end is one the person still holds. */
  readonly rangeText: (start: string, end: string | null | undefined) => string;
}

/**
 * Gives the texts of the dates of the library in the active language. The names of the months come from the
 * translation files and not from the browser, so each language has one spelling. A stored text that is no date is
 * shown as it is.
 *
 * @returns The functions that turn the written form of a date into a text.
 */
export const useDateTexts = (): DateTexts => {
  const { t } = useTranslation("library");

  const dateText = (written: string): string => {
    const date = readPartialDate(written);
    const month = date?.month === undefined ? undefined : monthNames[date.month - 1];
    return date === undefined || month === undefined
      ? written
      : t("date.monthYear", { month: t(`month.${month}`), year: date.year });
  };

  return {
    dateText,
    rangeText: (start, end) =>
      t("date.range", { start: dateText(start), end: end == null ? t("date.present") : dateText(end) }),
  };
};
