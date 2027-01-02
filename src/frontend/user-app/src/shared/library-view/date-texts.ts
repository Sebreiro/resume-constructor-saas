import { useTranslation } from "@/shared/i18n";
import { monthNames, readPartialDate } from "./partial-date";

/**
 * What {@link useDateTexts} gives a part that shows dates.
 */
export interface DateTexts {
  /** Gives the text of one date: the month and the year, or the year alone when the date has no month. */
  readonly dateText: (written: string) => string;

  /**
   * Gives the text of a start and an end. A start without an end still goes on, an end without a start is a date alone,
   * and without both there is no text.
   */
  readonly rangeText: (start: string | null | undefined, end: string | null | undefined) => string | undefined;

  /** Gives the text of the date something was issued on. */
  readonly issuedText: (written: string) => string;

  /** Gives the text of the last date something is valid on, which fits a past date and a later one. */
  readonly validUntilText: (written: string) => string;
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
    rangeText: (start, end) => {
      const endText = end == null ? undefined : dateText(end);
      return start == null ? endText : t("date.range", { start: dateText(start), end: endText ?? t("date.present") });
    },
    issuedText: (written) => t("date.issued", { date: dateText(written) }),
    validUntilText: (written) => t("date.validUntil", { date: dateText(written) }),
  };
};
