import type { Locator, Page } from "@playwright/test";
import {
  expectAccountPage,
  expectFocusOn,
  makeVerifiedAccount,
  submitSignInForm,
  tabThrough,
  testPassword,
} from "./account.ts";
import type { FocusStop } from "./account.ts";
import { expect } from "./fixtures.ts";

/**
 * The path of the library page.
 */
export const libraryPath = "/library";

/**
 * The English texts of the library page that every spec of the library needs.
 */
export const libraryTexts = {
  title: "Your library",
  profile: "Profile",
  contacts: "Contacts",
  summaries: "Summaries",
  work: "Work experience",
  education: "Education",
  skills: "Skills",
  languages: "Languages",
  projects: "Projects",
  certifications: "Certifications",
  ownSections: "Your own sections",
  addContact: "Add a contact",
  addJob: "Add a job",
  addRole: "Add a role",
  addBullet: "Add a bullet",
  noName: "No name yet. Your name and your location stand at the top of every resume.",
  noContacts: "No contacts yet. Add an e-mail address, a phone number or a link.",
  noSummaries:
    "No summaries yet. A summary says in a few lines who you are; keep one for each kind of job you look for.",
  noJobs: "No jobs yet. Add a job with its first role, and then the bullets that say what you did.",
  noEducation: "No education yet. Add a degree, a diploma or a course of study.",
  noSkills: "No skills yet. Make a group, such as Design tools, and then add the skills in it.",
  noLanguages: "No languages yet. Add each language you speak, with your level.",
  noProjects: "No projects yet. Add work you want to show that is not part of a job.",
  noCertifications:
    "No certifications yet. Add a certificate or a license, with its dates and its link if it has them.",
  noOwnSections:
    "No sections of your own yet. Add one for anything else, such as volunteering, awards or publications.",
  save: "Save",
  cancel: "Cancel",
  edit: "Edit",
  moveUp: "Move up",
  moveDown: "Move down",
  delete: "Delete",
  savedNow: "Saved now",
  useSaved: "Use the saved text",
  saveMine: "Save mine over it",
  changed:
    "This was changed in another tab or on another device after you opened it. " +
    "Your text is not saved yet. Choose which one to keep.",
  finishFirst: "This text is not saved yet. Save it or press Cancel first.",
  saving: "Saving…",
  changedSince: "What you wrote first is saved. What you changed after that is not saved yet.",
} as const;

/**
 * The buttons of one item of the library.
 */
export interface LibraryItem {
  /** Finds a button of the item by its text, such as "Edit". The name of a button is its text and then its item. */
  readonly button: (text: string) => Locator;
}

/**
 * The sections of the library page, in the order of the page: the texts of the headings of level 2, which are the texts
 * of the links to them too.
 */
export const sectionNames = [
  libraryTexts.profile,
  libraryTexts.summaries,
  libraryTexts.work,
  libraryTexts.education,
  libraryTexts.skills,
  libraryTexts.languages,
  libraryTexts.projects,
  libraryTexts.certifications,
  libraryTexts.ownSections,
] as const;

/**
 * What each part of an empty library says, by its heading.
 */
export const emptyParts = [
  [libraryTexts.profile, libraryTexts.noName],
  [libraryTexts.contacts, libraryTexts.noContacts],
  [libraryTexts.summaries, libraryTexts.noSummaries],
  [libraryTexts.work, libraryTexts.noJobs],
  [libraryTexts.education, libraryTexts.noEducation],
  [libraryTexts.skills, libraryTexts.noSkills],
  [libraryTexts.languages, libraryTexts.noLanguages],
  [libraryTexts.projects, libraryTexts.noProjects],
  [libraryTexts.certifications, libraryTexts.noCertifications],
  [libraryTexts.ownSections, libraryTexts.noOwnSections],
] as const;

/**
 * The stops of the Tab key on the links to the sections, in the order of the page. They stand above the first section.
 */
export const sectionLinkStops: readonly FocusStop[] = sectionNames.map((name) => ({
  landmark: "main",
  role: "link",
  name,
}));

/**
 * Finds a part of the library page by its heading.
 *
 * @param page - The page of the test.
 * @param heading - The heading of the part, such as "Profile".
 * @returns The part.
 */
export const partOf = (page: Page, heading: string): Locator =>
  page.getByRole("main").getByRole("region", { name: heading, exact: true });

/**
 * Finds an item of the library by its name.
 *
 * @param page - The page of the test.
 * @param name - The name of the item as its buttons say it: "Profile", a company, a role title.
 * @returns The item.
 */
export const itemNamed = (page: Page, name: string): LibraryItem => ({
  button: (text) => page.getByRole("main").getByRole("button", { name: `${text} ${name}`, exact: true }),
});

/**
 * Waits until the library is on the page.
 *
 * @param page - The page of the test, on its way to the library.
 */
export const expectLibrary = async (page: Page): Promise<void> => {
  await expect(page.getByRole("heading", { level: 1 })).toHaveText(libraryTexts.title);
  await expect(partOf(page, libraryTexts.profile)).toBeVisible();
};

/**
 * Opens the library page of a signed-in user by its address. It ends when the library is on the page.
 *
 * @param page - The page of the test.
 */
export const openLibrary = async (page: Page): Promise<void> => {
  await page.goto(libraryPath);

  await expectLibrary(page);
};

/**
 * Makes an account of its own and signs it in, from the page that says its address is verified. The sign-in page opens
 * with the link of the header, because a new load of the app takes seconds while many browsers run on one machine. It
 * ends on the account page.
 *
 * @param page - The page of the test.
 * @returns The address of the account.
 */
const signInNewAccount = async (page: Page): Promise<string> => {
  const address = await makeVerifiedAccount(page);
  await page.getByRole("banner").getByRole("link", { name: "Sign in", exact: true }).press("Enter");
  await submitSignInForm(page, address, testPassword);
  await expectAccountPage(page, address);

  return address;
};

/**
 * Goes to the library with the link of the header. It ends when the library is on the page.
 *
 * @param page - A page of a signed-in user.
 */
const goToLibrary = async (page: Page): Promise<void> => {
  await page.getByRole("banner").getByRole("link", { name: "Library", exact: true }).press("Enter");

  await expectLibrary(page);
};

/**
 * Makes an account of its own, signs it in and opens its library, which is empty.
 *
 * @param page - The page of the test.
 * @returns The address of the account.
 */
export const openNewLibrary = async (page: Page): Promise<string> => {
  const address = await signInNewAccount(page);
  await goToLibrary(page);

  return address;
};

/**
 * What a test types into the form of a contact.
 */
export interface TypedContact {
  /** The kind, by its text in the select. */
  readonly kind: string;

  /** The label of the field of the value, which follows the kind. */
  readonly field: string;

  /** The value. */
  readonly value: string;

  /** The label, for the kind "Other" only. */
  readonly label?: string;
}

/**
 * Adds a contact with the keyboard, from the button to Enter in the last field. It ends when the contact is saved and
 * the button has focus again.
 *
 * @param page - The page of the test.
 * @param contact - What is typed.
 */
export const addContact = async (page: Page, { kind, field, value, label }: TypedContact): Promise<void> => {
  const addButton = page.getByRole("button", { name: libraryTexts.addContact, exact: true });
  await addButton.press("Enter");
  await expectFocusOn(page, { landmark: "main", role: "combobox", name: "Kind" });
  await page.getByLabel("Kind", { exact: true }).selectOption(kind);
  if (label !== undefined) {
    await page.getByLabel("Label", { exact: true }).fill(label);
  }
  await page.getByLabel(field, { exact: true }).fill(value);
  await saveForm(page);

  await expectFocusOn(page, { landmark: "main", role: "button", name: libraryTexts.addContact });
};

/**
 * What a test types into the form of a new job.
 */
export interface TypedJob {
  /** The company. */
  readonly company: string;

  /** The title of its first role. */
  readonly title: string;

  /** The year the role started. */
  readonly startYear: string;

  /** The year the role ended; the person still works there when absent. */
  readonly endYear?: string;
}

/**
 * Adds a job with its first role with the keyboard alone, from the button to Enter on "Save". It ends when the job is
 * saved and its company has focus.
 *
 * @param page - The page of the test.
 * @param job - What is typed.
 */
export const addJob = async (page: Page, { company, title, startYear, endYear }: TypedJob): Promise<void> => {
  const { keyboard } = page;
  const field = (role: FocusStop["role"], name: string): FocusStop => ({ landmark: "main", role, name });
  await page.getByRole("button", { name: libraryTexts.addJob, exact: true }).press("Enter");
  await expectFocusOn(page, field("textbox", "Company"));
  await keyboard.type(company);
  await tabThrough(page, [field("textbox", "One-line description (optional)"), field("textbox", "Role title")]);
  await keyboard.type(title);
  await tabThrough(page, [
    field("textbox", "Location (optional)"),
    field("combobox", "Start month"),
    field("textbox", "Start year"),
  ]);
  await keyboard.type(startYear);
  await tabThrough(page, [field("checkbox", "I work here now")]);
  if (endYear === undefined) {
    await keyboard.press("Space");
  } else {
    await tabThrough(page, [field("combobox", "End month"), field("textbox", "End year")]);
    await keyboard.type(endYear);
  }
  await tabThrough(page, [field("button", libraryTexts.save)]);
  await saveForm(page);

  await expectFocusOn(page, field("heading", company));
};

/**
 * Presses Enter where keyboard focus is, on "Save" or in a field of the open form, which saves the form. It ends when
 * the form has closed, so the server stored the change and the page shows the library that was read after it.
 *
 * @param page - The page of the test.
 */
export const saveForm = async (page: Page): Promise<void> => {
  await page.keyboard.press("Enter");

  await expect(page.getByRole("main").getByRole("form")).toHaveCount(0);
};

/**
 * The three stops of the field of a bullet, in the order of the Tab key.
 */
export const bulletField = {
  bold: { landmark: "main", role: "button", name: "Bold" },
  link: { landmark: "main", role: "button", name: "Link" },
  area: { landmark: "main", role: "textbox", name: "Text of the bullet" },
} as const satisfies Readonly<Record<string, FocusStop>>;

/**
 * Finds the area in which the text of a bullet is written.
 *
 * @param page - The page of the test, with the form of a bullet open.
 * @returns The area.
 */
export const bulletArea = (page: Page): Locator =>
  page.getByRole("main").getByRole("textbox", { name: bulletField.area.name, exact: true });

/**
 * Finds the bullets of the work experience.
 *
 * @param page - The page of the test.
 * @returns The list items.
 */
export const bulletsOf = (page: Page): Locator => partOf(page, libraryTexts.work).getByRole("listitem");

/**
 * Opens the form of a new bullet with the keyboard. It ends when the area has focus.
 *
 * @param page - The page of the test.
 * @param title - The title of the role.
 */
export const openNewBullet = async (page: Page, title: string): Promise<void> => {
  await itemNamed(page, title).button(libraryTexts.addBullet).press("Enter");

  await expectFocusOn(page, bulletField.area);
};

/**
 * Adds a bullet of plain text with the keyboard. It ends when the bullet is saved and the add button has focus again.
 *
 * @param page - The page of the test.
 * @param title - The title of the role.
 * @param text - What is typed.
 */
export const addBullet = async (page: Page, title: string, text: string): Promise<void> => {
  await openNewBullet(page, title);
  await page.keyboard.type(text);
  await saveForm(page);

  await expectFocusOn(page, { landmark: "main", role: "button", name: `${libraryTexts.addBullet} ${title}` });
};

/**
 * Selects characters with the keyboard, from the end of the text to its start.
 *
 * @param page - The page of the test. Keyboard focus is in the text of a bullet, which is one line long.
 * @param after - How many characters stand after the selection.
 * @param length - How many characters are selected.
 */
export const selectBack = async ({ keyboard }: Page, after: number, length: number): Promise<void> => {
  await keyboard.press("End");
  for (let left = after; left > 0; left -= 1) {
    await keyboard.press("ArrowLeft");
  }
  for (let left = length; left > 0; left -= 1) {
    await keyboard.press("Shift+ArrowLeft");
  }
};

/**
 * Presses a key of the editor together with its command key, which is Cmd on a Mac and Ctrl everywhere else. The editor
 * asks the browser for its platform, and a browser of a test may call itself a Mac on another system, so the test asks
 * the same.
 *
 * @param page - The page of the test. Keyboard focus is in the text of a bullet.
 * @param key - The key, such as "b" for bold.
 */
export const pressCommand = async (page: Page, key: string): Promise<void> => {
  const isMac = await page.evaluate(() => navigator.platform.startsWith("Mac"));

  await page.keyboard.press(`${isMac ? "Meta" : "Control"}+${key}`);
};

/**
 * What a person reads in a formatted text: its words, which of them are bold, and where its links lead.
 */
export interface ReadText {
  /** The whole text. */
  readonly text: string;

  /** The bold parts, in order. */
  readonly bold: readonly string[];

  /** The text and the address of each link, in order. */
  readonly links: readonly (readonly [text: string, address: string])[];
}

/**
 * Sees that an element shows one formatted text, a stored bullet or the area it is written in, whatever its markup is.
 * The text is compared as it is, with every blank.
 *
 * @param paragraph - The element that holds the text and nothing else.
 * @param expected - The words, the bold parts and the links.
 */
export const expectText = async (paragraph: Locator, expected: ReadText): Promise<void> => {
  const read = (): Promise<ReadText> =>
    paragraph.evaluate((element) => ({
      text: element.textContent,
      bold: [...element.querySelectorAll("strong")].map(({ textContent }) => textContent),
      links: [...element.querySelectorAll("a")].map((link) => [link.textContent, link.getAttribute("href") ?? ""]),
    }));

  await expect.poll(read, `the text "${expected.text}"`).toEqual(expected);
};

/**
 * A part of a bullet in {@link LibraryContent}, as the API takes it.
 */
export interface FilledRun {
  /** The words. */
  readonly text: string;

  /** Whether they are bold. */
  readonly bold: boolean;

  /** The address they link to. */
  readonly link?: string;
}

/**
 * A role in {@link LibraryContent}.
 */
export interface FilledRole {
  /** The title. */
  readonly title: string;

  /** The start, a year or a year with its month such as "2021-03". */
  readonly start: string;

  /** The end; the person still works there when absent. */
  readonly end?: string;

  /** The location. */
  readonly location?: string;

  /** The bullets. */
  readonly bullets?: readonly (readonly FilledRun[])[];
}

/**
 * What {@link openFilledLibrary} puts into a library, in the order of the page.
 */
export interface LibraryContent {
  /** The profile. */
  readonly profile?: { readonly fullName: string; readonly location?: string };

  /** The contacts, each with its kind by the name the API has for it. */
  readonly contacts?: readonly { readonly type: string; readonly value: string; readonly label?: string }[];

  /** The jobs, each with at least one role. */
  readonly jobs?: readonly {
    readonly company: string;
    readonly description?: string;
    readonly roles: readonly [FilledRole, ...FilledRole[]];
  }[];
}

/**
 * Makes an account of its own, signs it in, fills its library and opens it. The items are sent by the page with the
 * requests of the app, because a test that looks at a full library does not prove how it was typed.
 *
 * @param page - The page of the test.
 * @param content - What the library holds.
 * @returns The address of the account.
 */
export const openFilledLibrary = async (page: Page, content: LibraryContent): Promise<string> => {
  const address = await signInNewAccount(page);
  await page.evaluate(async ({ profile, contacts = [], jobs = [] }) => {
    const send = async <Answer>(method: string, path: string, body?: object): Promise<Answer> => {
      const answer = await fetch(`/api/library${path}`, {
        method,
        headers: { "Content-Type": "application/json", "X-RC-Request": "1" },
        ...(body === undefined ? {} : { body: JSON.stringify(body) }),
      });
      if (!answer.ok) {
        throw new Error(`${method} ${path} answered ${String(answer.status)}: ${await answer.text()}`);
      }
      return (await answer.json()) as Answer;
    };
    const { libraryId } = await send<{ readonly libraryId: string }>("GET", "");
    if (profile !== undefined) {
      await send("PUT", "/profile", { libraryId, ...profile });
    }
    for (const contact of contacts) {
      await send("POST", "/contacts", { libraryId, ...contact });
    }
    for (const { roles, ...job } of jobs) {
      const [{ bullets: firstBullets = [], ...firstRole }, ...laterRoles] = roles;
      const added = await send<{ readonly id: string; readonly roles: readonly { readonly id: string }[] }>(
        "POST",
        "/jobs",
        { libraryId, ...job, role: firstRole },
      );
      const filled = [{ id: added.roles[0]?.id ?? "", bullets: firstBullets }];
      for (const { bullets = [], ...role } of laterRoles) {
        const { id } = await send<{ readonly id: string }>("POST", `/jobs/${added.id}/roles`, role);
        filled.push({ id, bullets });
      }
      for (const { id, bullets } of filled) {
        for (const runs of bullets) {
          await send("POST", `/roles/${id}/bullets`, { runs });
        }
      }
    }
  }, content);
  await goToLibrary(page);

  return address;
};
