import { useLinkProps } from "@tanstack/react-router";
import { useLayoutEffect, useRef, useState } from "react";
import type { KeyboardEvent, ReactNode } from "react";
import { toRequestDisplayState } from "@/api";
import { toFormProblem, TryAgainButton, useProblemProps } from "@/shared/forms";
import { useTranslation } from "@/shared/i18n";
import { showSection } from "@/shared/page-parts";
import { Button, TextLink } from "@/shared/ui";
import styles from "./save-bar.module.css";
import { useBarInPlace } from "./use-bar-in-place";

/**
 * What the changes of the resume are doing: the phases of their queue, `ResumeChangePhase`.
 */
export type SavePhase = "rest" | "sending" | "retrying" | "readingAgain" | "failed" | "refused";

/**
 * What the bar reads of the state of the queue. A `ResumeChangeState` fits it, and no longer does when the queue gets a
 * phase that the bar has no text for.
 */
export interface SaveState {
  /** What the queue does now. */
  readonly phase: SavePhase;

  /** Why the last changes were not stored. It can be there in other phases than `failed` too. */
  readonly error: unknown;
}

/**
 * The props of {@link SaveBar}.
 */
export interface SaveBarProps {
  /** The id of the resume, which stands in the address of the page. */
  readonly resumeId: string;

  /** The state of the queue. It is another object for each new state, so each failure is announced. */
  readonly save: SaveState;

  /** Sends the changes that failed once more. */
  readonly onTryAgain: () => void;

  /** Puts the bar at rest after the word that the page was changed elsewhere. */
  readonly onClose: () => void;
}

/**
 * How the line looks in each phase: the color of its dot, its text, and the button under it. Only the phase at rest
 * says that everything is saved. A phase without an entry does not compile.
 */
const looks = {
  rest: { tone: "success", key: "save.saved", button: "none" },
  sending: { tone: "progress", key: "form.saving", button: "none" },
  retrying: { tone: "progress", key: "form.saving", button: "tryAgain" },
  readingAgain: { tone: "progress", key: "form.saving", button: "none" },
  failed: { tone: "problem", key: "save.failed", button: "tryAgain" },
  refused: { tone: "problem", key: "save.changedElsewhere", button: "close" },
} as const satisfies Readonly<Record<SavePhase, object>>;

/**
 * Gives a number for each state, so the alert of a failure is a new element also when the failure before it had the
 * same text.
 */
const useStateNumber = (save: SaveState): number => {
  const [known, setKnown] = useState({ save, number: 0 });

  if (known.save !== save) {
    setKnown({ save, number: known.number + 1 });
  }
  return known.number;
};

/**
 * Gives the sentence of a failure and its trace id line. An answer that cannot be read has no sentence: the shared one
 * asks the user to reload the page, and a reload would lose the changes.
 */
const useReason = (error: unknown): { readonly text?: string; readonly traceIdLine?: string | undefined } => {
  const { t } = useTranslation("account");
  const problemProps = useProblemProps();
  const state = toRequestDisplayState(error, "failed");
  const problem = toFormProblem(state, {
    fields: [],
    problemText: (code) => (code === "RateLimited" ? t("problem.rateLimited") : undefined),
  });
  return problem === undefined || state.kind === "invalid-response" ? {} : problemProps(problem, 0);
};

const SaveLine = ({ save }: Pick<SaveBarProps, "save">) => {
  const { t } = useTranslation("resumes");
  const { t: libraryText } = useTranslation("library");
  const number = useStateNumber(save);
  const reason = useReason(save.error);
  const { tone, key } = looks[save.phase];

  if (tone !== "problem") {
    return (
      <p className={styles["line"]} data-tone={tone}>
        {key === "form.saving" ? libraryText(key) : t(key)}
      </p>
    );
  }
  const shown = save.phase === "failed" ? reason : {};
  return (
    <>
      <p key={number} className={styles["line"]} data-tone={tone} role="alert">
        {shown.text === undefined ? t(key) : `${t(key)} ${shown.text}`}
      </p>
      {shown.traceIdLine === undefined ? null : <p className={styles["trace"]}>{shown.traceIdLine}</p>}
    </>
  );
};

/**
 * A key that is held down presses a button once, or a held Enter would send the same changes again and again.
 */
const ignoreHeldKey = (event: KeyboardEvent): void => {
  if (event.key === "Enter" && event.repeat) {
    event.preventDefault();
  }
};

/**
 * The place of the button of the bar. When the button leaves while it has focus, focus goes to the first link of the
 * bar, so the page does not scroll and the user stays where the answer is.
 */
const ButtonPlace = ({ children }: { readonly children: ReactNode }) => {
  const placeRef = useRef<HTMLDivElement>(null);

  useLayoutEffect(() => {
    const place = placeRef.current;
    const link = place?.parentElement?.parentElement?.querySelector("a");
    return () => {
      if (place?.contains(document.activeElement) === true) {
        link?.focus({ preventScroll: true });
      }
    };
  }, []);

  return (
    <div ref={placeRef} className={styles["button"]} onKeyDown={ignoreHeldKey}>
      {children}
    </div>
  );
};

const SaveButton = ({ save: { phase }, onTryAgain, onClose }: Omit<SaveBarProps, "resumeId">) => {
  const { t } = useTranslation("resumes");

  switch (looks[phase].button) {
    case "none":
      return null;
    case "tryAgain":
      return (
        <ButtonPlace key="tryAgain">
          <TryAgainButton
            isWaiting={phase === "retrying"}
            onPress={() => {
              if (phase === "failed") {
                onTryAgain();
              }
            }}
          />
        </ButtonPlace>
      );
    case "close":
      return (
        <ButtonPlace key="close">
          <Button variant="outlined" size="compact" onClick={onClose}>
            {t("save.close")}
          </Button>
        </ButtonPlace>
      );
  }
};

/**
 * A link to one of the two regions. It moves the view and the focus by itself when the router answers the press, as the
 * links to the sections do, because the address can stand at that region already.
 */
const RegionLink = ({
  resumeId,
  region,
}: Pick<SaveBarProps, "resumeId"> & { readonly region: "choices" | "content" }) => {
  const { t } = useTranslation("resumes");
  const link = useLinkProps({ to: "/resumes/$resumeId", params: { resumeId }, hash: region });

  return (
    <TextLink
      {...link}
      className={styles[region]}
      aria-current={undefined}
      onClick={(event) => {
        link.onClick?.(event);
        if (event.defaultPrevented) {
          showSection(region);
        }
      }}
    >
      {t(region === "choices" ? "bar.toSections" : "bar.toContent")}
    </TextLink>
  );
};

/**
 * The bar of the composer, which stays at the top of the window while choices or content are in view. It says whether
 * the changes of the resume are saved, and it has the link to the choices and, where the content stands under them, the
 * one to the content.
 *
 * Its calm texts are no live region, because a screen reader would say them after every tick. A failure and the word of
 * a change elsewhere are an alert, a new element each time.
 *
 * {@link useBarInPlace} holds the page under it in place when its text gets longer or shorter.
 *
 * @param props - The id of the resume, the state of its changes and the functions of the two buttons.
 * @returns The bar.
 */
export const SaveBar = ({ resumeId, ...saving }: SaveBarProps) => {
  const barRef = useBarInPlace();

  return (
    <div ref={barRef} className={styles["bar"]}>
      <div className={styles["inside"]}>
        <div className={styles["save"]}>
          <SaveLine save={saving.save} />
          <SaveButton {...saving} />
        </div>
        <p className={styles["links"]}>
          <RegionLink resumeId={resumeId} region="choices" />
          <RegionLink resumeId={resumeId} region="content" />
        </p>
      </div>
    </div>
  );
};
