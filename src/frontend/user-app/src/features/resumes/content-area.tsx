import { useId, useLayoutEffect, useRef, useSyncExternalStore } from "react";
import type { RefObject } from "react";
import { useTranslation } from "@/shared/i18n";
import type { ResolvedResume } from "@/shared/resume";
import styles from "./content-area.module.css";
import { firstDifference } from "./first-difference";
import { ResumeContent } from "./resume-content";

/**
 * The props of {@link ContentArea}.
 */
export interface ContentAreaProps {
  /** What the resume shows. */
  readonly resume: ResolvedResume;
}

/**
 * The window in which the area scrolls in itself. It is the one of the rule in the style of the area.
 */
const wideWindow = window.matchMedia("(width >= 960px)");

const followWindow = (onChange: () => void): (() => void) => {
  wideWindow.addEventListener("change", onChange);
  return () => {
    wideWindow.removeEventListener("change", onChange);
  };
};

const useIsWide = (): boolean => useSyncExternalStore(followWindow, () => wideWindow.matches);

/**
 * Finds the first line of a part: the first place in it that has no other one in it, or the part itself.
 */
const firstLineOf = (part: Element): Element => {
  const first = part.querySelector("[data-place]");
  return first === null ? part : firstLineOf(first);
};

/**
 * Scrolls the area by the least that shows where a part begins: its upper edge and everything down to the end of its
 * first line, so a new section is seen with its first item. When both do not fit, the upper edge is shown. Nothing else
 * scrolls: `scrollIntoView` would move the page too. An area without a scroll of its own stays as it is.
 */
const showPlace = (area: Element, place: string): void => {
  const part = area.querySelector(`[data-place="${CSS.escape(place)}"]`);
  if (part === null) {
    return;
  }
  const edge = area.getBoundingClientRect().top + area.clientTop;
  const above = part.getBoundingClientRect().top - edge;
  const below = firstLineOf(part).getBoundingClientRect().bottom - edge - area.clientHeight;
  const top = above < 0 ? Math.floor(above) : Math.ceil(Math.min(above, Math.max(below, 0)));
  area.scrollBy({ top, behavior: "instant" });
};

/**
 * Brings the first place where the resume says something else than at the last drawing into sight, before the browser
 * paints. The first drawing scrolls nothing.
 */
const useChangeInSight = (areaRef: RefObject<Element | null>, resume: ResolvedResume): void => {
  const shownRef = useRef(resume);

  useLayoutEffect(() => {
    const place = firstDifference(shownRef.current, resume);
    shownRef.current = resume;
    if (areaRef.current !== null && place !== undefined) {
      showPlace(areaRef.current, place);
    }
  }, [areaRef, resume]);
};

/**
 * The region "Content" of the composer: its heading, and a card with what the resume shows. It gets that one value and
 * knows nothing of the choices, of a request or of the page around it, so another view of the same value can stand in
 * its card or beside it. Its id is the address of the link that leads to it, and its heading takes focus from code.
 *
 * From a window width of 960 px the card scrolls in itself. Then it is a stop of the Tab key with the name of the
 * region, so the keyboard can scroll it. After a change it shows the first place that says something else.
 *
 * The region stands 16 px under the bar of the page, whose height the page gives in the custom property
 * `--bar-height`.
 *
 * @param props - What the resume shows.
 * @returns The region.
 */
export const ContentArea = ({ resume }: ContentAreaProps) => {
  const { t } = useTranslation("resumes");
  const headingId = useId();
  const areaRef = useRef<HTMLDivElement>(null);
  const isWide = useIsWide();
  useChangeInSight(areaRef, resume);

  return (
    <section id="content" className={styles["region"]} aria-labelledby={headingId}>
      <h2 id={headingId} className={styles["heading"]} tabIndex={-1}>
        {t("content.heading")}
      </h2>
      <div
        ref={areaRef}
        className={styles["area"]}
        {...(isWide && { role: "group", tabIndex: 0, "aria-labelledby": headingId })}
      >
        <ResumeContent resume={resume} />
      </div>
    </section>
  );
};
