import type { Page } from "@playwright/test";
import { expectFocusOn, reachableStops, stopsThrough, tabReachesLinks } from "./account.ts";
import type { FocusStop } from "./account.ts";
import { expect } from "./fixtures.ts";
import { openFilledLibrary } from "./library-content.ts";
import type { LibraryContent } from "./library-content.ts";
import { inMain, libraryTexts, openLibrary, sectionLinkStops } from "./library.ts";

const headerStops: readonly FocusStop[] = [
  { landmark: "banner", role: "link", name: "Resume Constructor" },
  { landmark: "banner", role: "link", name: "Resumes" },
  { landmark: "banner", role: "link", name: "Library" },
  { landmark: "banner", role: "link", name: "Account" },
  { landmark: "banner", role: "button", name: "Sign out" },
  { landmark: "banner", role: "combobox", name: "Language" },
];

/**
 * The stops under the library page.
 */
export const footerStops: readonly FocusStop[] = [
  { landmark: "contentinfo", role: "link", name: "Terms of Service" },
  { landmark: "contentinfo", role: "link", name: "Privacy Policy" },
];

/**
 * The button of an item or of a list in an item, such as "Edit Example Works".
 *
 * @param text - Its own text.
 * @param name - The name of the item.
 * @returns The stop.
 */
export const buttonStop = (text: string, name: string): FocusStop => inMain("button", `${text} ${name}`);

/**
 * Gives the stops of the action row of an item, in their order.
 *
 * @param name - The name of the item in the names of its buttons.
 * @param buttons - The texts of the buttons the item has; all four when absent.
 * @returns The stops.
 */
export const actionsOf = (
  name: string,
  buttons: readonly string[] = [libraryTexts.edit, libraryTexts.moveUp, libraryTexts.moveDown, libraryTexts.delete],
): readonly FocusStop[] => buttons.map((text) => buttonStop(text, name));

/**
 * The stops of the action row of an item that is alone in its list, so it has nowhere to move.
 *
 * @param name - The name of the item in the names of its buttons.
 * @returns The stops.
 */
export const actionsOfOnly = (name: string): readonly FocusStop[] =>
  actionsOf(name, [libraryTexts.edit, libraryTexts.delete]);

/**
 * The stops of the items in each part of the page, without the button that adds to the part. A part that is left out is
 * empty.
 */
type PartStops = Readonly<
  Partial<
    Record<
      | "profile"
      | "contacts"
      | "summaries"
      | "work"
      | "education"
      | "skills"
      | "languages"
      | "projects"
      | "certifications"
      | "ownSections",
      readonly FocusStop[]
    >
  >
>;

/**
 * Gives the stops of the sections of the page at rest, in the order of the page. Each list ends with the button that
 * adds to it, which stands there in every library, so a test names only the stops of its items.
 *
 * @param parts - The stops of the items. An empty profile is the button that adds it.
 * @returns The stops.
 */
export const stopsOfSections = ({
  profile = [inMain("button", "Add your profile")],
  contacts = [],
  summaries = [],
  work = [],
  education = [],
  skills = [],
  languages = [],
  projects = [],
  certifications = [],
  ownSections = [],
}: PartStops): readonly FocusStop[] => [
  ...profile,
  ...contacts,
  inMain("button", libraryTexts.addContact),
  ...summaries,
  inMain("button", libraryTexts.addSummary),
  ...work,
  inMain("button", libraryTexts.addJob),
  ...education,
  inMain("button", libraryTexts.addEducation),
  ...skills,
  inMain("button", libraryTexts.addSkillGroup),
  ...languages,
  inMain("button", libraryTexts.addLanguage),
  ...projects,
  inMain("button", libraryTexts.addProject),
  ...certifications,
  inMain("button", libraryTexts.addCertification),
  ...ownSections,
  inMain("button", libraryTexts.addOwnSection),
];

/**
 * Sees that keyboard focus is on one element, and that a person sees it there: the element has the focus ring and some
 * of it stands inside the window.
 *
 * @param page - The page of the test.
 * @param stop - The element.
 */
export const expectSeenFocusOn = async (page: Page, stop: FocusStop): Promise<void> => {
  await expectFocusOn(page, stop);
  const readRing = () =>
    page.locator(":focus").evaluate((element) => {
      const { outlineStyle, outlineWidth, outlineColor } = getComputedStyle(element);
      const { top, bottom, left, right } = element.getBoundingClientRect();
      const isInWindow = bottom > 0 && right > 0 && top < window.innerHeight && left < window.innerWidth;
      return { outlineStyle, outlineWidth, outlineColor, isInWindow };
    });

  await expect.poll(readRing, `the focus ring of the ${stop.role} "${stop.name}"`).toEqual({
    outlineStyle: "solid",
    outlineWidth: "2px",
    outlineColor: "rgb(11, 98, 196)",
    isInWindow: true,
  });
};

/**
 * Presses a key once for each stop and sees focus arrive on it with its ring.
 *
 * @param page - The page of the test.
 * @param stops - The stops, in order, from where focus is.
 * @param key - The key, "Tab" or "Shift+Tab".
 */
const walk = async (page: Page, stops: readonly FocusStop[], key = "Tab"): Promise<void> => {
  for (const stop of stops) {
    await page.keyboard.press(key);

    await expectSeenFocusOn(page, stop);
  }
};

/**
 * What {@link startJourney} gives a test.
 */
export interface Journey {
  /** Walks with Tab to a stop of the page at rest, over every stop before it, from its top or from another stop. */
  readonly walkTo: (stop: FocusStop, after?: FocusStop) => Promise<void>;

  /** Walks with Tab over these stops from where focus is, without the links a browser does not stop on. */
  readonly walkOn: (stops: readonly FocusStop[]) => Promise<void>;

  /** Walks with Shift and Tab over these stops from where focus is. They are in the order of the walk, with no link. */
  readonly walkBack: (stops: readonly FocusStop[]) => Promise<void>;

  /** Sees that no pointer touched the page since the journey began. */
  readonly expectNoPointer: () => Promise<void>;
}

/**
 * Opens a filled library for a test that uses nothing but keys from then on, with focus at the top of the page.
 *
 * @param page - The page of the test.
 * @param content - What the library holds.
 * @param stops - The stops of the sections at rest, from {@link stopsOfSections}. The links to the sections stand
 * before them.
 * @returns The walks of the journey.
 */
export const startJourney = async (
  page: Page,
  content: LibraryContent,
  stops: readonly FocusStop[],
): Promise<Journey> => {
  const reachesLinks = await tabReachesLinks(page);
  await openFilledLibrary(page, content);
  await openLibrary(page);
  const all = [...headerStops, ...sectionLinkStops, ...stops, ...footerStops];
  const own = (stop: FocusStop): FocusStop =>
    all.find(({ role, name }) => role === stop.role && name === stop.name) ?? stop;
  await page.evaluate(() => {
    const presses: string[] = [];
    Object.assign(window, { pointerPresses: presses });
    for (const type of ["pointerdown", "mousedown", "touchstart"]) {
      document.addEventListener(type, () => presses.push(type), true);
    }
  });

  return {
    walkTo: (stop, after) =>
      walk(
        page,
        reachableStops(stopsThrough(all, own(stop), after === undefined ? undefined : own(after)), reachesLinks),
      ),
    walkOn: (part) => walk(page, reachableStops(part, reachesLinks)),
    walkBack: (part) => walk(page, part, "Shift+Tab"),
    expectNoPointer: async () => {
      const presses = await page.evaluate(
        () => (window as unknown as { readonly pointerPresses: readonly string[] }).pointerPresses,
      );
      expect(presses).toEqual([]);
    },
  };
};
