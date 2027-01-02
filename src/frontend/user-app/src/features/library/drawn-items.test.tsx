import { beforeEach, expect, test, vi } from "vitest";
import { page, userEvent } from "vitest/browser";
import type { Locator } from "vitest/browser";
import { applyLibraryMock, mockFilledLibrary, releaseHeldLibraryRequests, sentLibraryRequests } from "@/api";
import type { LibraryOperationName, LibraryResponseDto } from "@/api";
import { ItemActions } from "./item-actions";
import { ItemView } from "./item-view";
import {
  button,
  libraryWith,
  renderLibraryScreen,
  sectionLists,
  testBullet,
  testContact,
  testJob,
  testRole,
} from "./library-test-page";

vi.mock("./item-actions", { spy: true });
vi.mock("./item-view", { spy: true });

const contacts = [1, 2, 3, 4].map((number) => testContact(number, `+351 90${String(number)}`));

const roles = [
  testRole(1, "Lead", { bullets: [testBullet(1, "one"), testBullet(2, "two"), testBullet(3, "three")] }),
  testRole(2, "Engineer", { bullets: [testBullet(4, "four"), testBullet(5, "five")] }),
  testRole(3, "Tester", { bullets: [testBullet(6, "six")] }),
];

const jobs = [testJob(1, "Example Works", ...roles), testJob(2, "Northwind", testRole(4, "Trainee"))];

const library = libraryWith({ profile: mockFilledLibrary.profile, contacts, jobs, ...sectionLists });

const { summaries, education, skillGroups, spokenLanguages, projects, certifications, customSections } = sectionLists;

/**
 * The name of each item of the library in these tests, by its id. The profile has none and is called by its kind.
 */
const names = new Map<string | undefined, string>([
  ...contacts.map(({ id, value }) => [id, value] as const),
  ...jobs.map(({ id, company }) => [id, company] as const),
  ...jobs.flatMap((job) => job.roles.map(({ id, title }) => [id, title] as const)),
  ...roles.flatMap(({ bullets }) => bullets.map(({ id, runs }) => [id, runs[0]?.text ?? ""] as const)),
  ...summaries.map(({ id, label }) => [id, label] as const),
  ...education.map(({ id, qualification }) => [id, qualification] as const),
  ...customSections.flatMap((section) => [section, ...section.items]).map(({ id, title }) => [id, title] as const),
  ...[
    ...skillGroups.flatMap((group) => [group, ...group.skills]),
    ...spokenLanguages,
    ...projects,
    ...certifications,
  ].map(({ id, name }) => [id, name] as const),
]);

/**
 * Gives the names of the items that were drawn since the last {@link forgetDrawn}, each one once.
 */
const drawnItems = (): string[] => {
  const drawn = [...vi.mocked(ItemView).mock.calls, ...vi.mocked(ItemActions).mock.calls];
  return [...new Set(drawn.map(([{ item }]) => names.get(item.id) ?? item.kind))].toSorted();
};

const forgetDrawn = (): void => {
  vi.mocked(ItemView).mockClear();
  vi.mocked(ItemActions).mockClear();
};

/**
 * Renders the library page and forgets what its first drawing drew.
 */
const renderDrawn = async () => {
  const rendered = await renderLibraryScreen({ library });
  await expect.element(button("Edit Northwind")).toBeVisible();
  forgetDrawn();
  return rendered;
};

const inRole = (role: string): Locator => page.getByRole("group", { name: role, exact: true });

const [form, save, cancel] = [page.getByRole("form"), button("Save"), button("Cancel")];

/**
 * An item of each kind the page shows, with its "Edit" and with what holds it.
 */
const items = [
  { name: "profile", edit: button("Edit Profile"), around: [], saves: "saveProfile" },
  { name: "+351 902", edit: button("Edit Phone +351 902"), around: [], saves: "editContact" },
  { name: "Example Works", edit: button("Edit Example Works"), around: [], saves: "editJob" },
  { name: "Engineer", edit: button("Edit Engineer"), around: ["Example Works"], saves: "editRole" },
  {
    name: "two",
    edit: inRole("Lead").getByRole("button", { name: "Edit Bullet 2", exact: true }),
    around: ["Lead", "Example Works"],
    saves: "editBullet",
  },
  { name: "Backend roles", edit: button("Edit Backend roles"), around: [], saves: "editSummary" },
  { name: "Diploma in Testing", edit: button("Edit Diploma in Testing"), around: [], saves: "editEducation" },
  { name: "Example tools", edit: button("Edit Example tools"), around: [], saves: "editSkillGroup" },
  { name: "Sample editor", edit: button("Edit Sample editor"), around: ["Example tools"], saves: "editSkill" },
  { name: "Esperanto", edit: button("Edit Esperanto"), around: [], saves: "editSpokenLanguage" },
  { name: "Example planner", edit: button("Edit Example planner"), around: [], saves: "editProject" },
  { name: "Example certificate", edit: button("Edit Example certificate"), around: [], saves: "editCertification" },
  { name: "Volunteering", edit: button("Edit Volunteering"), around: [], saves: "editCustomSection" },
  {
    name: "Example festival",
    edit: button("Edit Example festival"),
    around: ["Volunteering"],
    saves: "editCustomItem",
  },
] as const satisfies readonly {
  readonly name: string;
  readonly edit: Locator;
  readonly around: readonly string[];
  readonly saves: LibraryOperationName;
}[];

/**
 * Opens the form of an item and types one letter at the end of its first text field.
 */
const typeInto = async (edit: Locator): Promise<void> => {
  await edit.click();
  await expect.element(form).toBeVisible();
  await form.getByRole("textbox").first().click();
  await userEvent.keyboard("{End}7");
};

beforeEach(forgetDrawn);

test("the first drawing draws every item", async () => {
  await renderLibraryScreen({ library });

  expect(drawnItems()).toEqual(["profile", ...names.values()].toSorted());
});

test.for(items)("a form that opens, takes a text and closes draws its item only: $name", async ({ name, edit }) => {
  await renderDrawn();

  await typeInto(edit);
  await cancel.click();

  await expect.element(edit).toHaveFocus();
  expect(drawnItems()).toEqual([name]);
});

test.for([
  "Add a contact",
  "Add a job",
  "Add a role Example Works",
  "Add a bullet Lead",
  "Add a summary",
  "Add an education entry",
  "Add a skill group",
  "Add a skill Example tools",
  "Add a language",
  "Add a project",
  "Add a certification",
  "Add a section",
  "Add an item Volunteering",
])("the form of a new item draws no item: %s", async (name) => {
  await renderDrawn();

  await typeInto(button(name));
  await cancel.click();

  await expect.element(button(name)).toHaveFocus();
  expect(drawnItems()).toEqual([]);
});

test.for([
  { name: "+351 902", remove: button("Delete Phone +351 902") },
  { name: "Northwind", remove: button("Delete Northwind") },
  { name: "Engineer", remove: button("Delete Engineer") },
  { name: "six", remove: inRole("Tester").getByRole("button", { name: "Delete Bullet 1", exact: true }) },
  ...[
    "Backend roles",
    "Diploma in Testing",
    "Example tools",
    "Sample editor",
    "Esperanto",
    "Example planner",
    "Example certificate",
    "Volunteering",
    "Example festival",
  ].map((name) => ({ name, remove: button(`Delete ${name}`) })),
])("a question that opens and closes draws its item only: $name", async ({ name, remove }) => {
  await renderDrawn();

  await remove.click();
  await button("Keep it").click();

  await expect.element(remove).toHaveFocus();
  expect(drawnItems()).toEqual([name]);
});

test.for(items)(
  "a save lets every button wait, and draws its item and what holds it: $name",
  async ({ name, edit, around, saves }) => {
    const { announced } = await renderDrawn();
    const others = items.filter((item) => item.name !== name).map((item) => item.edit);
    await applyLibraryMock({ calls: { [saves]: "loading" } });
    await typeInto(edit);

    await save.click();

    await expect.poll(sentLibraryRequests).toHaveLength(1);
    for (const other of others) {
      await expect.element(other).toHaveAttribute("aria-disabled", "true");
    }
    expect([[], [name]]).toContainEqual(drawnItems());
    releaseHeldLibraryRequests();

    await expect.poll(announced).toBe("Saved.");
    for (const other of others) {
      await expect.element(other).toHaveAttribute("aria-disabled", "false");
    }
    expect(drawnItems()).toEqual([name, ...around].toSorted());
  },
);

test("a move draws the items of its list, and in the end what holds them", async () => {
  const { announced } = await renderDrawn();
  await applyLibraryMock({ calls: { orderBullets: "loading" } });
  const moveDown = inRole("Lead").getByRole("button", { name: /^Move down Bullet /u });

  await moveDown.first().click();

  await expect.poll(sentLibraryRequests).toHaveLength(1);
  await expect.element(moveDown.nth(1)).toHaveAttribute("aria-disabled", "true");
  expect(drawnItems()).toEqual(["one", "three", "two"]);
  releaseHeldLibraryRequests();

  await expect.poll(announced).toBe("Bullet: now 2 of 3.");
  await expect.element(moveDown.nth(1)).toHaveAttribute("aria-disabled", "false");
  expect(drawnItems()).toEqual(["Example Works", "Lead", "one", "three", "two"]);
});

test("a delete draws only what stands in another place by then", async () => {
  const { announced } = await renderDrawn();

  await button("Delete Phone +351 901").click();
  await button("Delete the contact").click();

  await expect.poll(announced).toBe("Deleted.");
  await expect.element(button("Move up Phone +351 902")).toHaveAttribute("aria-disabled", "true");
  expect(drawnItems()).toEqual(["+351 901", "+351 902"]);
});

/**
 * Puts a library on the page as a change in another tab does.
 */
const readAgain = async ({ queryClient }: Awaited<ReturnType<typeof renderDrawn>>, next: LibraryResponseDto) => {
  await applyLibraryMock({ library: next });
  await queryClient.refetchQueries();
};

test("a library that says the same draws nothing, and one with another item draws what stands beside it", async () => {
  const rendered = await renderDrawn();

  await readAgain(rendered, structuredClone(library));
  expect(drawnItems()).toEqual([]);
  await readAgain(rendered, { ...library, contacts: [...contacts, testContact(5, "new")] });

  await expect.element(button("Edit Phone new")).toBeVisible();
  expect(drawnItems()).toEqual(["+351 904", "contact"]);
});

test("a button of an item that was not drawn again moves it in the list of now", async () => {
  const rendered = await renderDrawn();
  const added = testContact(5, "new");
  await readAgain(rendered, { ...library, contacts: [...contacts, added] });
  await expect.element(button("Edit Phone new")).toBeVisible();
  expect(drawnItems()).not.toContain("+351 901");

  await button("Move down Phone +351 901").click();

  const [first, second, ...rest] = contacts.map(({ id }) => id);
  await expect.poll(sentLibraryRequests).toHaveLength(1);
  expect(sentLibraryRequests()[0]?.body).toEqual({ ids: [second, first, ...rest, added.id] });
});

test("a button of an item that was not drawn again knows of the changed form and of the running save", async () => {
  await renderDrawn();
  await applyLibraryMock({ calls: { editContact: "loading" } });
  const other = button("Edit Engineer");
  await typeInto(button("Edit Phone +351 902"));

  await other.click();

  await expect
    .element(form.getByRole("alert"))
    .toHaveTextContent("This text is not saved yet. Save it or press Cancel first.");
  await expect.element(save).toHaveFocus();
  await save.click();
  await expect.element(other).toHaveAttribute("aria-disabled", "true");
  await other.click({ force: true });
  await expect.element(form).toHaveAccessibleName("Edit contact");
  expect(drawnItems()).toEqual(["+351 902"]);
});
