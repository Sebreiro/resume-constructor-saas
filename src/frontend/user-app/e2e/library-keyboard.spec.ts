import type { FocusStop } from "./account.ts";
import { expect, test } from "./fixtures.ts";
import type { LibraryContent } from "./library-content.ts";
import {
  actionsOf,
  actionsOfOnly,
  buttonStop,
  expectSeenFocusOn,
  footerStops,
  startJourney,
  stopsOfSections,
} from "./library-journey.ts";
import {
  bulletArea,
  bulletField,
  bulletsOf,
  expectText,
  inMain,
  libraryTexts,
  partOf,
  pressCommand,
  saveForm,
  selectBack,
} from "./library.ts";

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

const addContactButton = inMain("button", libraryTexts.addContact);

const addJobButton = inMain("button", libraryTexts.addJob);

const addRoleButton = buttonStop(libraryTexts.addRole, company);

const addBulletButton = buttonStop(libraryTexts.addBullet, title);

const bulletOf = (text: string) => [{ text, bold: false }];

const jobWithBullets = (...bullets: readonly string[]): LibraryContent => ({
  jobs: [{ company, roles: [{ title, start: "2020", bullets: bullets.map(bulletOf) }] }],
});

/**
 * Gives the stops of a library with nothing but the job of {@link jobWithBullets}.
 *
 * @param bullets - The stops of its bullets.
 */
const jobStops = (...bullets: readonly FocusStop[]): readonly FocusStop[] =>
  stopsOfSections({
    work: [
      ...actionsOfOnly(company),
      ...actionsOf(title, [libraryTexts.edit]),
      ...bullets,
      addBulletButton,
      addRoleButton,
    ],
  });

test("with the keyboard alone a user adds a job with its first role", async ({ page }) => {
  const { keyboard } = page;
  const { walkTo, walkOn, expectNoPointer } = await startJourney(page, {}, stopsOfSections({}));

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
  await walkOn([...actionsOfOnly(company), ...actionsOf(title, [libraryTexts.edit]), addBulletButton]);
  await expectNoPointer();
});

test("with the keyboard alone a user adds a bullet with a bold word and a link", async ({ page }) => {
  const { keyboard } = page;
  const address = inMain("textbox", "Link address");
  const back = inMain("button", "Back to the text");
  const { walkTo, walkOn, expectNoPointer } = await startJourney(page, jobWithBullets(), jobStops());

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
  const { walkTo, walkOn, expectNoPointer } = await startJourney(
    page,
    jobWithBullets("First", "Second", "Third"),
    jobStops(...[1, 2, 3].flatMap((number) => actionsOf(`Bullet ${String(number)}`))),
  );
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
  const question = inMain(
    "group",
    "Delete this contact? You cannot undo this. It also disappears from every resume that shows it.",
  );
  const remove = inMain("button", `${libraryTexts.delete} Website ${site}`);
  const contacts = [
    { type: "Email", value: email },
    { type: "Website", value: site },
  ];
  const { walkTo, walkOn, expectNoPointer } = await startJourney(
    page,
    { contacts },
    stopsOfSections({
      contacts: [...actionsOf(`E-mail ${email}`), inMain("link", site), ...actionsOf(`Website ${site}`)],
    }),
  );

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
  await walkOn([...actionsOfOnly(`E-mail ${email}`), addContactButton]);
  await expectNoPointer();
});

const work = "https://example.test/work";

const planner = "https://planner.example.test/about";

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
          bullets: [bulletOf("Led a team"), [{ text: "the work", bold: false, link: work }]],
        },
        { title: earlierTitle, start: "2018", end: "2021-02" },
      ],
    },
  ],
  summaries: [
    { label: "Backend roles", runs: bulletOf("Builds quiet systems") },
    { runs: [{ text: "my talk", bold: true, link: work }] },
  ],
  education: [
    { qualification: "BSc in Physics", institution: "Example University", start: "2015", end: "2018" },
    { qualification: "MSc in Statistics", institution: "Sample Institute" },
  ],
  skillGroups: [{ name: "Design tools", skills: ["Drawing", "Sketching"] }, { name: "Databases" }],
  languages: [
    { name: "Portuguese", level: "B2" },
    { name: "Ukrainian", level: "Native" },
  ],
  projects: [{ name: "Route planner", link: planner }, { name: "Seed library" }],
  certifications: [{ name: "First aid" }, { name: "Forklift license", link: work }],
  ownSections: [
    { title: "Volunteering", items: [{ title: "Festival" }, { title: "Food bank" }] },
    { title: "Awards", items: [{ title: "Best talk", runs: [{ text: "the prize", bold: false, link: work }] }] },
  ],
};

const fullLibraryStops = stopsOfSections({
  profile: actionsOf("Profile", [libraryTexts.edit]),
  contacts: [...actionsOf(`E-mail ${email}`), inMain("link", site), ...actionsOf(`Talks ${site}`)],
  summaries: [...actionsOf("Backend roles"), inMain("link", "my talk"), ...actionsOf("Summary 2")],
  work: [
    ...actionsOfOnly(company),
    ...actionsOf(title),
    ...actionsOf("Bullet 1"),
    inMain("link", "the work"),
    ...actionsOf("Bullet 2"),
    addBulletButton,
    ...actionsOf(earlierTitle),
    buttonStop(libraryTexts.addBullet, earlierTitle),
    addRoleButton,
  ],
  education: [...actionsOf("BSc in Physics"), ...actionsOf("MSc in Statistics")],
  skills: [
    ...actionsOf("Design tools"),
    ...actionsOf("Drawing"),
    ...actionsOf("Sketching"),
    buttonStop(libraryTexts.addSkill, "Design tools"),
    ...actionsOf("Databases"),
    buttonStop(libraryTexts.addSkill, "Databases"),
  ],
  languages: [...actionsOf("Portuguese"), ...actionsOf("Ukrainian")],
  projects: [inMain("link", planner), ...actionsOf("Route planner"), ...actionsOf("Seed library")],
  certifications: [...actionsOf("First aid"), inMain("link", work), ...actionsOf("Forklift license")],
  ownSections: [
    ...actionsOf("Volunteering"),
    ...actionsOf("Festival"),
    ...actionsOf("Food bank"),
    buttonStop(libraryTexts.addOwnItem, "Volunteering"),
    ...actionsOf("Awards"),
    inMain("link", "the prize"),
    ...actionsOfOnly("Best talk"),
    buttonStop(libraryTexts.addOwnItem, "Awards"),
  ],
});

test("Tab reads every item of a full library in the order of the page, and no heading is a stop", async ({ page }) => {
  const { walkTo, walkOn } = await startJourney(page, fullLibrary, fullLibraryStops);

  await walkTo(inMain("button", libraryTexts.addOwnSection));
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
  const { walkTo, walkOn, expectNoPointer } = await startJourney(
    page,
    jobWithBullets("Led a team"),
    jobStops(...actionsOfOnly("Bullet 1")),
  );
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
