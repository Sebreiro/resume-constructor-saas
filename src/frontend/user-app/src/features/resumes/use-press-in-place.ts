import { Component, createElement, useState } from "react";
import type { MouseEvent, ReactNode } from "react";
import { isFocusWith } from "@/shared/page-parts";
import type { ResumeChoices } from "@/shared/resume";
import { freeFromBar, readBarRoom, readCoveredHeight } from "./use-bar-in-place";

/**
 * A control or a region with its place in the window.
 */
interface Place {
  readonly element: Element;
  readonly top: number;
}

/**
 * What the page was like right before it changed.
 */
interface PageBefore {
  /** What can be kept in place, the best first. */
  readonly places: readonly Place[];

  /** The ids of what takes focus when the control with focus is gone, the nearest first; of no use when none had it. */
  readonly nextFocusIds: readonly string[];

  /** The room of the bar. */
  readonly barRoom: number;

  /** Whether the bar touched the control with focus. */
  readonly wasCovered: boolean;
}

const placeOf = (element: Element): Place => ({ element, top: element.getBoundingClientRect().top });

/**
 * Remembers which control is pressed, and where the last one was put back. A page stands at whole pixels only, so a
 * control comes back up to half a pixel off. Without the first place those halves would add up, and a button that is
 * pressed again and again would leave the pointer.
 */
const createPressNote = () => {
  let clicked: Element | null = null;
  let pressed: Element | null = null;
  let held: Place | undefined;

  return {
    onClickCapture: ({ target }: MouseEvent): void => {
      clicked = target instanceof Element ? target.closest("button, input") : null;
    },
    notePress: (): void => {
      pressed = clicked;
    },
    takePressed: (): Element | null => {
      const taken = pressed;
      pressed = null;
      return taken;
    },
    placeToHold: (element: Element): Place => {
      const now = placeOf(element);
      return held?.element === element && Math.abs(held.top - now.top) <= 1 ? held : now;
    },
    noteHeld: (place: Place): void => {
      held = place;
    },
  };
};

const headingIdsAround = (element: Element | null | undefined): readonly string[] => {
  const region = element?.closest("section[aria-labelledby]");
  return region === null || region === undefined
    ? []
    : [region.getAttribute("aria-labelledby") ?? "", ...headingIdsAround(region.parentElement)];
};

/**
 * Gives the ids of the checkbox of the item, of the heading of its section and of the heading of the region.
 */
const nextFocusIdsOf = (focused: Element | null): readonly string[] => [
  focused?.closest("li")?.querySelector("input")?.id ?? "",
  ...headingIdsAround(focused),
];

const isInSight = (element: Element): boolean => {
  const { top, bottom } = element.getBoundingClientRect();
  return bottom > readBarRoom() && top < window.innerHeight;
};

const giveFocusOn = ({ nextFocusIds }: PageBefore): void => {
  if (!isFocusWith(null)) {
    return;
  }
  const next = nextFocusIds.map((id) => document.getElementById(id)).find((element) => element !== null);
  next?.focus({ preventScroll: true });
  next?.scrollIntoView({ block: "nearest", behavior: "instant" });
};

interface PlaceKeeperProps {
  /** The choices of this drawing. Another object is what changes the page. */
  readonly choices: ResumeChoices;

  /** What is known of the presses. It is the same object at each drawing. */
  readonly note: ReturnType<typeof createPressNote>;
}

/**
 * Draws nothing. It measures the page right before React changes it, which only a class can do, and puts it back in
 * place after that. It stands behind everything that changes, so the bar has done its own step by then.
 */
class PlaceKeeper extends Component<PlaceKeeperProps> {
  override getSnapshotBeforeUpdate({ choices }: PlaceKeeperProps): PageBefore | null {
    if (choices === this.props.choices) {
      return null;
    }
    const { note } = this.props;

    return {
      places: [note.takePressed(), ...document.querySelectorAll("#choices input, #content")]
        .filter((element) => element !== null)
        .filter(isInSight)
        .map(note.placeToHold),
      nextFocusIds: nextFocusIdsOf(document.activeElement),
      barRoom: readBarRoom(),
      wasCovered: readCoveredHeight() > 0,
    };
  }

  override componentDidUpdate(_props: PlaceKeeperProps, _state: unknown, before: PageBefore | null): void {
    if (before === null) {
      return;
    }
    const place = before.places.find(({ element }) => element.isConnected);
    if (place !== undefined) {
      window.scrollBy({ top: placeOf(place.element).top - place.top, behavior: "instant" });
      this.props.note.noteHeld(place);
    }
    giveFocusOn(before);
    if (!before.wasCovered || before.barRoom !== readBarRoom()) {
      freeFromBar();
    }
  }

  override render(): ReactNode {
    return null;
  }
}

/**
 * What {@link usePressInPlace} gives.
 */
export interface PressInPlace {
  /** Notes the control that is pressed. It belongs on an element around the choices. */
  readonly onClickCapture: (event: MouseEvent) => void;

  /** Says that the press goes out, so its control is the one to keep. */
  readonly notePress: () => void;

  /** Draws nothing and does the work. It stands behind the bar, the choices and the content. */
  readonly keeper: ReactNode;
}

/**
 * Keeps the page in place when the choices change.
 *
 * - After a press its button or checkbox stays where it was in the window, as far as the page can scroll, so it can be
 *   pressed again, also when a section of 200 items went past it.
 * - After a change from elsewhere the first choice in the window stays, or the content where no choice is in sight.
 * - Focus stays where it is. Only when its control is gone does it go to the checkbox of the item, else to the heading
 *   of its section, else to the heading of the choices.
 *
 * @param choices - The choices of this drawing.
 * @returns What the page needs for it.
 */
export const usePressInPlace = (choices: ResumeChoices): PressInPlace => {
  const [note] = useState(createPressNote);

  return {
    onClickCapture: note.onClickCapture,
    notePress: note.notePress,
    keeper: createElement(PlaceKeeper, { choices, note }),
  };
};
