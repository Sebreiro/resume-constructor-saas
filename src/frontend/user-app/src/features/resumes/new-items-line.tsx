import { useLayoutEffect, useRef, useState } from "react";
import { useTranslation } from "@/shared/i18n";
import { Button } from "@/shared/ui";
import styles from "./choices-part.module.css";

/**
 * The props of {@link NewItemsLine}.
 */
export interface NewItemsLineProps {
  /** How many new items the resume has. */
  readonly count: number;

  /** Goes to the first of them. */
  readonly onFirst: () => void;

  /** Leaves all of them out. */
  readonly onLeaveOutAll: () => void;
}

/**
 * Keeps the height that an element has while it says a number, for the time after that. The height is read again at
 * each number, and when the width of the window changes it.
 *
 * @returns The ref of the element.
 */
const useKeptHeight = (count: number) => {
  const elementRef = useRef<HTMLDivElement>(null);

  useLayoutEffect(() => {
    const element = elementRef.current;
    if (element === null || count === 0) {
      return undefined;
    }
    element.style.minHeight = "";
    let { height } = element.getBoundingClientRect();
    const watcher = new ResizeObserver(() => {
      ({ height } = element.getBoundingClientRect());
    });
    watcher.observe(element);
    return () => {
      watcher.disconnect();
      element.style.minHeight = `${String(height)}px`;
    };
  }, [count]);

  return elementRef;
};

/**
 * Says how many items of the library are new since the resume was made, with a way to the first one and a way to leave
 * all of them out. The line comes with the first new item, when the page opens or later, and it stays until the page is
 * opened again: when none is left it says so and keeps its height, so the last tick does not pull the page up.
 *
 * @param props - The number and the two functions.
 * @returns The line, or nothing as long as there was no new item.
 */
export const NewItemsLine = ({ count, onFirst, onLeaveOutAll }: NewItemsLineProps) => {
  const { t } = useTranslation("resumes");
  const [hasCome, setHasCome] = useState(count > 0);
  const lineRef = useKeptHeight(count);

  if (count > 0 && !hasCome) {
    setHasCome(true);
  }
  if (!hasCome) {
    return null;
  }
  return (
    <div ref={lineRef} className={styles["newItems"]}>
      <p className={styles["sentence"]}>{count > 0 ? t("new.count", { count }) : t("new.none")}</p>
      {count > 0 ? (
        <div className={styles["newActions"]}>
          <Button variant="outlined" size="compact" onClick={onFirst}>
            {t("new.first")}
          </Button>
          <Button variant="outlined" size="compact" onClick={onLeaveOutAll}>
            {t("new.leaveOutAll")}
          </Button>
        </div>
      ) : null}
    </div>
  );
};
