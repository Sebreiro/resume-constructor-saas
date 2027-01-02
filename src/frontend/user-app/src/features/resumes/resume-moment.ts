import { useTranslation } from "@/shared/i18n";
import { monthNames } from "@/shared/library-view";

const twoFigures = (part: number): string => String(part).padStart(2, "0");

/**
 * Gives the text of the moment a resume was made, in the active language and the time zone of the browser: the month,
 * the day, the year and the time. Names of resumes may repeat, and the time tells two resumes of one day apart. The
 * name of the month and the order of the parts come from the translation files, and the clock has 24 hours in every
 * language.
 *
 * @returns The function that turns the moment of an answer into its text.
 */
export const useResumeMoment = (): ((createdAt: string) => string) => {
  const { t } = useTranslation("resumes");
  const { t: libraryText } = useTranslation("library");

  return (createdAt) => {
    const moment = new Date(createdAt);
    const month = monthNames[moment.getMonth()];
    return t("list.moment", {
      month: month === undefined ? "" : libraryText(`month.${month}`),
      day: moment.getDate(),
      year: moment.getFullYear(),
      time: [moment.getHours(), moment.getMinutes()].map(twoFigures).join(":"),
    });
  };
};
