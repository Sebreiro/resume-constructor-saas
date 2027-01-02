import type { Page } from "@playwright/test";
import { expectFocusOn, reachableStops, stopsThrough, tabReachesLinks } from "./account.ts";
import type { FocusStop } from "./account.ts";
import { expect, test } from "./fixtures.ts";
import {
  bulletArea,
  bulletField,
  bulletsOf,
  expectText,
  libraryTexts,
  openFilledLibrary,
  openLibrary,
  partOf,
  pressCommand,
  saveForm,
  sectionLinkStops,
  selectBack,
} from "./library.ts";
import type { LibraryContent } from "./library.ts";

const inMain = (role: FocusStop["role"], name: string): FocusStop => ({ landmark: "main", role, name });

const headerStops: readonly FocusStop[] = [
  { landmark: "banner", role: "link", name: "Resume Constructor" },
  { landmark: "banner", role: "link", name: "Library" },
  { landmark: "banner", role: "link", name: "Account" },
  { landmark: "banner", role: "button", name: "Sign out" },
  { landmark: "banner", role: "combobox", name: "Language" },
];

const footerStops: readonly FocusStop[] = [
  { landmark: "contentinfo", role: "link", name: "Terms of Service" },
  { landmark: "contentinfo", role: "link", name: "Privacy Policy" },
];

const [company, title, earlierTitle] = ["Example Works", "Senior engineer", "Engineer"] as const;

const email = "olena@example.test";

const site = "https://olena.example.test/";

const save = inMain("button", libraryTexts.save);

const cancel = inMain("button", libraryTexts.cancel);

const roleTitle = inMain("textbox", "Role title");

/**
 * The stops of the fields of a role after its title, without the end, which is not there while the person still works
 * there.
 */
const roleRest: readonly FocusStop[] = [
  inMain("textbox", "Location (optional)"),
  inMain("combobox", "Start month"),
  inMain("textbox", "Start year"),
  inMain("checkbox", "I work here now"),
];

const endFields: readonly FocusStop[] = [inMain("combobox", "End month"), inMain("textbox", "End year")];

const addProfile = inMain("button", "Add your profile");

const addContactButton = inMain("button", libraryTexts.addContact);

const addJobButton = inMain("button", libraryTexts.addJob);

const addRoleButton = inMain("button", `${libraryTexts.addRole} ${company}`);

const addBulletButton = inMain("button", `${libraryTexts.addBullet} ${title}`);

/**
 * Gives the stops of the action row of an item, in their order.
 *
 * @param name - The name of the item in the names of its buttons.
 * @param buttons - The texts of the buttons the item has; all four when absent.
 * @returns The stops.
 */
const actionsOf = (
  name: string,
  buttons: readonly string[] = [libraryTexts.edit, libraryTexts.moveUp, libraryTexts.moveDown, libraryTexts.delete],
): readonly FocusStop[] => buttons.map((text) => inMain("button", `${text} ${name}`));

/**
 * Sees that keyboard focus is on one element, and that a person sees it there: the element has the focus ring and some
 * of it stands inside the window.
 *
 * @param page - The page of the test.
 * @param stop - The element.
 */
const expectSeenFocusOn = async (page: Page, stop: FocusStop): Promise<void> => {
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
 * Presses Tab once for each stop and sees focus arrive on it with its ring.
 *
 * @param page - The page of the test.
 * @param stops - The stops, in order, from where focus is.
 */
const walk = async (page: Page, stops: readonly FocusStop[]): Promise<void> => {
  for (const stop of stops) {
    await page.keyboard.press("Tab");

    await expectSeenFocusOn(page, stop);
  }
};

/**
 * What {@link startJourney} gives a test.
 */
interface Journey {
  /** Walks with Tab to a stop of the page at rest, over every stop before it, from its top or from another stop. */
  readonly walkTo: (stop: FocusStop, after?: FocusStop) => Promise<void>;

  /** Walks with Tab over these stops from where focus is, without the links a browser does not stop on. */
  readonly walkOn: (stops: readonly FocusStop[]) => Promise<void>;

  /** Sees that no pointer touched the page since the journey began. */
  readonly expectNoPointer: () => Promise<void>;
}

/**
 * Opens a filled library for a test that uses nothing but keys from then on, with focus at the top of the page.
 *
 * @param page - The page of the test.
 * @param content - What the library holds.
 * @param stops - The stops of the sections at rest, in order. The links to the sections stand before them.
 * @returns The walks of the journey.
 */
const startJourney = async (page: Page, content: LibraryContent, stops: readonly FocusStop[]): Promise<Journey> => {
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
    expectNoPointer: async () => {
      const presses = await page.evaluate(
        () => (window as unknown as { readonly pointerPresses: readonly string[] }).pointerPresses,
      );
      expect(presses).toEqual([]);
    },
  };
};

const bulletOf = (text: string) => [{ text, bold: false }];

const jobWithBullets = (...bullets: readonly string[]): LibraryContent => ({
  jobs: [{ company, roles: [{ title, start: "2020", bullets: bullets.map(bulletOf) }] }],
});

test("with the keyboard alone a user adds a job with its first role", async ({ page }) => {
  const { keyboard } = page;
  const { walkTo, walkOn, expectNoPointer } = await startJourney(page, {}, [
    addProfile,
    addContactButton,
    addJobButton,
  ]);

  await walkTo(addJobButton);
  await keyboard.press("Enter");
  await expectSeenFocusOn(page, inMain("textbox", "Company"));
  await keyboard.type(company);
  await walkOn([inMain("textbox", "One-line description (optional)")]);
  await keyboard.type("A maker of everything");
  await walkOn([inMain("textbox", "Role title")]);
  await keyboard.type(title);
  await walkOn([inMain("textbox", "Location (optional)")]);
  await keyboard.type("Lisbon");
  await walkOn([inMain("combobox", "Start month")]);
  for (let month = 0; month < 3; month += 1) {
    await keyboard.press("ArrowDown");
  }
  await walkOn([inMain("textbox", "Start year")]);
  await keyboard.type("2021");
  const lastStops = [inMain("checkbox", "I work here now"), ...endFields, save];
  await walkOn([...lastStops, cancel]);
  for (const stop of lastStops.toReversed()) {
    await keyboard.press("Shift+Tab");
    await expectSeenFocusOn(page, stop);
  }
  await keyboard.press("Space");
  await walkOn([save]);
  await saveForm(page);

  await expectSeenFocusOn(page, inMain("heading", company));
  const card = partOf(page, libraryTexts.work).getByRole("group", { name: company, exact: true });
  await expect(card.getByText("A maker of everything", { exact: true })).toBeVisible();
  await expect(card.getByRole("heading", { level: 4 })).toHaveText([title]);
  await expect(card.getByText("March 2021 – present", { exact: true })).toBeVisible();
  await walkOn([
    ...actionsOf(company, [libraryTexts.edit, libraryTexts.delete]),
    ...actionsOf(title, [libraryTexts.edit]),
    addBulletButton,
  ]);
  await expectNoPointer();
});

test("with the keyboard alone a user adds a bullet with a bold word and a link", async ({ page }) => {
  const { keyboard } = page;
  const address = inMain("textbox", "Link address");
  const back = inMain("button", "Back to the text");
  const { walkTo, walkOn, expectNoPointer } = await startJourney(page, jobWithBullets(), [
    addProfile,
    addContactButton,
    ...actionsOf(company, [libraryTexts.edit, libraryTexts.delete]),
    ...actionsOf(title, [libraryTexts.edit]),
    addBulletButton,
    addRoleButton,
    addJobButton,
  ]);

  await walkTo(addBulletButton);
  await keyboard.press("Enter");
  await expectSeenFocusOn(page, bulletField.area);
  await keyboard.type("Cut the time by half, see the work");
  await selectBack(page, ", see the work".length, "half".length);
  await pressCommand(page, "b");
  await selectBack(page, 0, "the work".length);
  await keyboard.press("Shift+Tab");
  await expectSeenFocusOn(page, bulletField.link);
  await keyboard.press("Enter");
  await expectSeenFocusOn(page, address);
  await keyboard.type("example.test/work");
  await walkOn([inMain("button", "Set the link")]);
  await keyboard.press("Enter");
  await expectSeenFocusOn(page, bulletField.area);

  for (const stop of [bulletField.link, bulletField.bold]) {
    await keyboard.press("Shift+Tab");
    await expectSeenFocusOn(page, stop);
  }
  await walkOn([bulletField.link]);
  await keyboard.press("Enter");
  await expectSeenFocusOn(page, address);
  await walkOn([inMain("button", "Set the link"), inMain("button", "Remove the link"), back, save, cancel]);
  await keyboard.press("Shift+Tab");
  await keyboard.press("Shift+Tab");
  await expectSeenFocusOn(page, back);
  await keyboard.press("Enter");
  await expectSeenFocusOn(page, bulletField.area);
  await walkOn([save]);
  await saveForm(page);

  await expectSeenFocusOn(page, addBulletButton);
  await expectText(bulletsOf(page).getByRole("paragraph"), {
    text: "Cut the time by half, see the work",
    bold: ["half"],
    links: [["the work", "https://example.test/work"]],
  });
  await expectNoPointer();
});

test("with the keyboard alone a user moves a bullet twice, and focus stays on the button", async ({ page }) => {
  const { keyboard } = page;
  const texts = bulletsOf(page).getByRole("paragraph");
  const { walkTo, walkOn, expectNoPointer } = await startJourney(page, jobWithBullets("First", "Second", "Third"), [
    addProfile,
    addContactButton,
    ...actionsOf(company, [libraryTexts.edit, libraryTexts.delete]),
    ...actionsOf(title, [libraryTexts.edit]),
    ...actionsOf("Bullet 1"),
    ...actionsOf("Bullet 2"),
    ...actionsOf("Bullet 3"),
    addBulletButton,
  ]);
  const moveUp = (number: number): FocusStop => inMain("button", `${libraryTexts.moveUp} Bullet ${String(number)}`);

  await walkTo(moveUp(3));
  for (const [place, order] of [
    [2, ["First", "Third", "Second"]],
    [1, ["Third", "First", "Second"]],
  ] as const) {
    await keyboard.press("Enter");
    await expect(page.getByRole("status").filter({ hasText: `Bullet: now ${String(place)} of 3.` })).toHaveCount(1);
    await expectSeenFocusOn(page, moveUp(place));
    await expect(texts).toHaveText(order);
  }

  const pressed = page.getByRole("button", { name: moveUp(1).name, exact: true });
  await expect(pressed).toHaveAttribute("aria-disabled", "true");
  await keyboard.press("Enter");
  await expectSeenFocusOn(page, moveUp(1));
  await walkOn(actionsOf("Bullet 1").slice(2));
  await expect(texts).toHaveText(["Third", "First", "Second"]);
  await expectNoPointer();
  await page.reload();
  await expect(texts).toHaveText(["Third", "First", "Second"]);
  await walkTo(moveUp(1));
  await expect(pressed).toHaveAttribute("aria-disabled", "true");
});

test("with the keyboard alone a user deletes a contact", async ({ page }) => {
  const { keyboard } = page;
  const question = inMain("group", "Delete this contact? You cannot undo this.");
  const remove = inMain("button", `${libraryTexts.delete} Website ${site}`);
  const contacts = [
    { type: "Email", value: email },
    { type: "Website", value: site },
  ];
  const { walkTo, walkOn, expectNoPointer } = await startJourney(page, { contacts }, [
    addProfile,
    ...actionsOf(`E-mail ${email}`),
    inMain("link", site),
    ...actionsOf(`Website ${site}`),
    addContactButton,
    addJobButton,
  ]);

  await walkTo(remove);
  await keyboard.press("Enter");
  await expectSeenFocusOn(page, question);
  await walkOn([inMain("button", "Delete the contact"), inMain("button", "Keep it")]);
  await keyboard.press("Enter");
  await expectSeenFocusOn(page, remove);
  await keyboard.press("Enter");
  await expectSeenFocusOn(page, question);
  await walkOn([inMain("button", "Delete the contact")]);
  await keyboard.press("Enter");

  await expectSeenFocusOn(page, inMain("heading", libraryTexts.contacts));
  const items = partOf(page, libraryTexts.contacts).getByRole("listitem");
  await expect(items).toHaveCount(1);
  await expect(items).toContainText(email);
  await walkOn([...actionsOf(`E-mail ${email}`, [libraryTexts.edit, libraryTexts.delete]), addContactButton]);
  await expectNoPointer();
});

/**
 * A library with one item of each kind at least, and a list with two items for each kind that can be moved but a job.
 */
const fullLibrary: LibraryContent = {
  profile: { fullName: "Olena Kovalchuk", location: "Lisbon" },
  contacts: [
    { type: "Email", value: email },
    { type: "Other", value: site, label: "Talks" },
  ],
  jobs: [
    {
      company,
      roles: [
        {
          title,
          start: "2021-03",
          bullets: [bulletOf("Led a team"), [{ text: "the work", bold: false, link: "https://example.test/work" }]],
        },
        { title: earlierTitle, start: "2018", end: "2021-02" },
      ],
    },
  ],
};

const fullLibraryStops: readonly FocusStop[] = [
  ...actionsOf("Profile", [libraryTexts.edit]),
  ...actionsOf(`E-mail ${email}`),
  inMain("link", site),
  ...actionsOf(`Talks ${site}`),
  addContactButton,
  ...actionsOf(company, [libraryTexts.edit, libraryTexts.delete]),
  ...actionsOf(title),
  ...actionsOf("Bullet 1"),
  inMain("link", "the work"),
  ...actionsOf("Bullet 2"),
  addBulletButton,
  ...actionsOf(earlierTitle),
  inMain("button", `${libraryTexts.addBullet} ${earlierTitle}`),
  addRoleButton,
  addJobButton,
];

test("Tab reads every item of a full library in the order of the page, and no heading is a stop", async ({ page }) => {
  const { walkTo, walkOn } = await startJourney(page, fullLibrary, fullLibraryStops);

  await walkTo(addJobButton);
  await walkOn(footerStops);
});

test("each form of a stored item has its fields, Save and Cancel in this order, and gives focus back", async ({
  page,
}) => {
  const { keyboard } = page;
  const { walkTo, walkOn, expectNoPointer } = await startJourney(page, fullLibrary, fullLibraryStops);
  const forms: readonly (readonly [item: string, first: FocusStop, ...rest: FocusStop[]])[] = [
    ["Profile", inMain("textbox", "Full name"), inMain("textbox", "Location (optional)")],
    [`E-mail ${email}`, inMain("combobox", "Kind"), inMain("textbox", "E-mail address")],
    [`Talks ${site}`, inMain("combobox", "Kind"), inMain("textbox", "Label"), inMain("textbox", "Link address")],
    [company, inMain("textbox", "Company"), inMain("textbox", "One-line description (optional)")],
    [title, roleTitle, ...roleRest],
    ["Bullet 1", bulletField.area],
    [earlierTitle, roleTitle, ...roleRest, ...endFields],
  ];
  let last: FocusStop | undefined;

  for (const [item, first, ...rest] of forms) {
    const edit = inMain("button", `${libraryTexts.edit} ${item}`);
    await walkTo(edit, last);
    last = edit;

    await keyboard.press("Enter");
    await expectSeenFocusOn(page, first);
    await walkOn([...rest, save, cancel]);
    await keyboard.press("Enter");
    await expectSeenFocusOn(page, edit);

    await keyboard.press("Enter");
    await expectSeenFocusOn(page, first);
    await walkOn([...rest, save]);
    await saveForm(page);
    await expectSeenFocusOn(page, edit);
  }
  await expectNoPointer();
});

test("a changed item gives focus to its Edit button, and a closed form of a new one to its add button", async ({
  page,
}) => {
  const { keyboard } = page;
  const { walkTo, walkOn, expectNoPointer } = await startJourney(page, jobWithBullets("Led a team"), [
    addProfile,
    addContactButton,
    ...actionsOf(company, [libraryTexts.edit, libraryTexts.delete]),
    ...actionsOf(title, [libraryTexts.edit]),
    ...actionsOf("Bullet 1", [libraryTexts.edit, libraryTexts.delete]),
    addBulletButton,
    addRoleButton,
    addJobButton,
  ]);
  const edit = inMain("button", `${libraryTexts.edit} Bullet 1`);

  await walkTo(edit);
  await keyboard.press("Enter");
  await expectSeenFocusOn(page, bulletField.area);
  await keyboard.type(" of four");
  await expect(bulletArea(page)).toHaveText("Led a team of four");
  await saveForm(page);
  await expectSeenFocusOn(page, edit);
  await expect(bulletsOf(page).getByRole("paragraph")).toHaveText("Led a team of four");

  let last = edit;
  const newForms: readonly (readonly [add: FocusStop, first: FocusStop, ...rest: FocusStop[]])[] = [
    [addBulletButton, bulletField.area],
    [addRoleButton, roleTitle, ...roleRest, ...endFields],
    [
      addJobButton,
      inMain("textbox", "Company"),
      inMain("textbox", "One-line description (optional)"),
      roleTitle,
      ...roleRest,
      ...endFields,
    ],
  ];
  for (const [add, first, ...rest] of newForms) {
    await walkTo(add, last);
    last = add;
    await keyboard.press("Enter");
    await expectSeenFocusOn(page, first);
    await walkOn([...rest, save, cancel]);
    await keyboard.press("Enter");
    await expectSeenFocusOn(page, add);
  }
  await expectNoPointer();
});
