import { expect, test } from "vitest";
import { page } from "vitest/browser";
import { applyLibraryMock, mockEmptyLibrary, sentLibraryRequests } from "@/api";
import type { LibraryResponseDto, SkillGroupResponseDto } from "@/api";
import { waitForArrival } from "@/shared/testing";
import {
  button,
  formField,
  gapBetween,
  heading,
  kindCases,
  languageRows,
  libraryWith,
  renderLibraryScreen,
  resizePage,
  showLanguage,
  testItem,
} from "./library-test-page";

const emptyText = "No skills in this group yet. Add them one at a time.";

const groupOf = (number: number, name: string, ...skills: readonly string[]): SkillGroupResponseDto =>
  testItem(number, { name, skills: skills.map((skill, index) => testItem(number * 100 + index, { name: skill })) });

const withGroups = (...skillGroups: readonly SkillGroupResponseDto[]): LibraryResponseDto =>
  libraryWith({ skillGroups: [...skillGroups] });

const languages = groupOf(1, "Programming languages", "C#", "SQL");

const tools = groupOf(2, "Design tools");

const marked = groupOf(3, "<b>Other</b> {{name}}");

const card = page.getByRole("group", { name: "Programming languages", exact: true });

const skillsHeading = heading("Skills");

const groupName = formField("Name of the group");

const editTyped = page.getByRole("button", { name: /^Edit Typed grou/u });

const withoutGroup = { library: withGroups(tools), focus: skillsHeading };

kindCases({
  edit: {
    name: "an edit of a skill group",
    operation: "editSkillGroup",
    library: withGroups(languages, tools),
    open: () => button("Edit Programming languages").click(),
    field: groupName,
    typed: "Typed group",
    kept: { operation: "editSkillGroup", version: 2, title: "Edit skill group", edit: editTyped, gone: withoutGroup },
    changed: {
      library: withGroups({ ...languages, version: 5, name: "Other group" }, tools),
      savedText: "Other group",
      version: 5,
      edit: page.getByRole("button", { name: /^Edit (?:Other|Typed) group$/u }),
    },
    gone: { what: "item", ...withoutGroup },
  },
  add: {
    name: "a new skill group",
    operation: "addSkillGroup",
    library: withGroups(tools),
    open: () => button("Add a skill group").click(),
    field: groupName,
    typed: "Typed group",
    kept: { operation: "editSkillGroup", version: 1, title: "Edit skill group", edit: editTyped, gone: withoutGroup },
  },
  list: {
    name: "the skill groups",
    items: [
      { item: groupOf(1, "Programming languages"), name: "Programming languages" },
      { item: tools, name: "Design tools" },
      { item: marked, name: "<b>Other</b> {{name}}" },
    ],
    libraryWith: (items) => withGroups(...items),
    order: "orderSkillGroups",
    remove: "deleteSkillGroup",
    addName: "Add a skill group",
    movedText: (position, total) => `Programming languages: now ${String(position)} of ${String(total)}.`,
    questionOf: (name) => `Delete “${name}”? You cannot undo this.`,
    confirmText: "Delete the group",
    heading: skillsHeading,
  },
});

test("each group is a card with its name as a heading and its skills as points of a list", async () => {
  const { textsIn } = await renderLibraryScreen({ library: withGroups(languages, tools) });
  const toolsCard = page.getByRole("group", { name: "Design tools", exact: true });

  await expect.element(card.getByRole("heading", { level: 3, name: "Programming languages" })).toBeVisible();

  expect(textsIn("skills", "h3")).toEqual(["Programming languages", "Design tools"]);
  expect(textsIn("skills", "li p")).toEqual(["C#", "SQL"]);
  expect(card.getByRole("list").getByRole("listitem").elements()).toHaveLength(2);
  expect(toolsCard.getByRole("list").elements()).toEqual([]);
  expect(gapBetween(card, toolsCard)).toBe(16);
  expect(gapBetween(toolsCard, button("Add a skill group"))).toBe(16);
});

test("a group without a skill says so above its add button, also after its last skill was deleted", async () => {
  const { announced, textsIn } = await renderLibraryScreen({
    library: withGroups(groupOf(1, "Programming languages", "C#")),
  });
  const addSkill = button("Add a skill Programming languages");
  await expect.element(card.getByText(emptyText, { exact: true })).not.toBeInTheDocument();

  await button("Delete C#").click();
  await button("Delete the skill").click();

  await expect.element(heading("Programming languages")).toHaveFocus();
  await expect.poll(announced).toBe("Deleted.");
  await expect.element(card.getByText(emptyText, { exact: true })).toBeVisible();
  expect(gapBetween(card.getByText(emptyText, { exact: true }), addSkill)).toBe(16);
  expect(textsIn("skills", "li p")).toEqual([]);
});

test("a new group has focus on its name and can take its first skill", async () => {
  const { announced, textsIn } = await renderLibraryScreen({ library: withGroups(tools) });

  await button("Add a skill group").click();
  await expect.element(page.getByRole("form", { name: "New skill group", exact: true })).toBeVisible();
  await expect.element(groupName).toHaveFocus();
  await expect.element(groupName).toBeRequired();
  await expect.element(groupName).toHaveAttribute("autocomplete", "off");
  await expect.element(groupName).toHaveAccessibleDescription("Such as Programming languages or Design tools.");
  await groupName.fill("  Programming   languages ");
  await button("Save").click();

  await expect.element(heading("Programming languages")).toHaveFocus();
  expect(announced()).toBe("Added.");
  expect(textsIn("skills", "h3")).toEqual(["Design tools", "Programming languages"]);
  await expect.element(card.getByText(emptyText, { exact: true })).toBeVisible();
  await expect.element(card.getByRole("button", { name: "Add a skill Programming languages" })).toBeVisible();
  expect(sentLibraryRequests()).toEqual([
    { operation: "addSkillGroup", body: { libraryId: mockEmptyLibrary.libraryId, name: "Programming languages" } },
  ]);
});

test.for([
  { language: "en", skills: [], text: "Delete “Tools”? You cannot undo this." },
  { language: "en", skills: ["C#"], text: "Delete “Tools” with 1 skill? You cannot undo this." },
  { language: "en", skills: ["C#", "SQL"], text: "Delete “Tools” with 2 skills? You cannot undo this." },
  { language: "es", skills: [], text: "¿Eliminar «Tools»? No podrás deshacerlo." },
  { language: "es", skills: ["C#"], text: "¿Eliminar «Tools» con 1 habilidad? No podrás deshacerlo." },
  { language: "es", skills: ["C#", "SQL"], text: "¿Eliminar «Tools» con 2 habilidades? No podrás deshacerlo." },
] as const)("the question counts the skills that go with the group: $text", async ({ language, skills, text }) => {
  const { textsIn } = await renderLibraryScreen({ library: withGroups(groupOf(1, "Tools", ...skills)) });
  await showLanguage(languageRows[language === "en" ? 0 : 1]);

  await button(language === "en" ? "Delete Tools" : "Eliminar Tools").click();

  await expect.element(page.getByRole("group", { name: text, exact: true })).toHaveFocus();
  expect(textsIn("skills", "li p")).toEqual(skills);
  expect(sentLibraryRequests()).toEqual([]);
});

test("the form of a group leaves its skills on the page, and a conflict shows the group without them", async () => {
  const { textsIn } = await renderLibraryScreen({ library: withGroups(languages) });
  await button("Edit Programming languages").click();
  await expect.element(groupName).toHaveFocus();
  expect(textsIn("skills", "li p")).toEqual(["C#", "SQL"]);
  await expect.element(button("Add a skill Programming languages")).toBeVisible();
  await groupName.fill("Languages");
  await applyLibraryMock({
    library: withGroups({ ...languages, version: 2, name: "Coding" }),
    calls: { editSkillGroup: "ItemChanged" },
  });

  await button("Save").click();

  const saved = page.getByRole("group", { name: "Saved now", exact: true });
  await expect.element(saved.getByText("Coding", { exact: true })).toBeVisible();
  expect(saved.getByText("C#", { exact: true }).elements()).toEqual([]);
  expect(textsIn("skills", "li p")).toEqual(["C#", "SQL"]);
});

test.for([
  { name: "  ", text: "Enter the name of the group.", sent: 0 },
  { name: "W".repeat(201), text: "This can have 200 characters at most.", sent: 0 },
  {
    name: "Tools",
    text: "This text holds a character that cannot be saved. Delete the text and type it again.",
    sent: 1,
  },
])("says what is wrong with the name of a group: $text", async ({ name, text, sent }) => {
  await renderLibraryScreen({ calls: { addSkillGroup: [{ field: "name", code: "Invalid" }] } });
  await button("Add a skill group").click();
  await groupName.fill(name);

  await button("Save").click();

  await expect.element(page.getByText(text, { exact: true })).toBeVisible();
  await expect.element(groupName).toHaveFocus();
  await waitForArrival();
  expect(sentLibraryRequests()).toHaveLength(sent);
});

test.for([
  { width: 960, gap: 8 },
  { width: 959, gap: 16 },
])("two skills are $gap pixels apart at $width pixels, each with a disc 16 pixels in", async ({ width, gap }) => {
  await resizePage(width);
  const { container } = await renderLibraryScreen({ library: withGroups(languages) });
  await expect.element(button("Edit C#")).toBeVisible();

  const list = card.getByRole("list");
  const items = [...container.querySelectorAll("#skills li")];
  const [first, second] = items.map((item) => item.getBoundingClientRect());

  expect(items.map((item) => getComputedStyle(item).listStyleType)).toEqual(["disc", "disc"]);
  expect(Math.round((second?.top ?? 0) - (first?.bottom ?? 0))).toBe(gap);
  expect(Math.round((first?.left ?? 0) - list.element().getBoundingClientRect().left)).toBe(16);
  expect(gapBetween(list, button("Add a skill Programming languages"))).toBe(16);
  expect(Math.round(list.element().getBoundingClientRect().top)).toBe(
    Math.round(button("Edit Programming languages").element().getBoundingClientRect().bottom) + 16,
  );
});

/**
 * The width a page of 320 pixels leaves for the library: a test draws it without the gutters of 24 pixels beside it.
 */
const phoneWidth = 320 - 2 * 24;

const rightmostIn = (box: Element): number =>
  Math.max(...[...box.querySelectorAll("*")].map((part) => part.getBoundingClientRect().right));

test.for([
  { ...languageRows[0], add: "Add a skill", remove: "Delete" },
  { ...languageRows[1], add: "Añadir una habilidad", remove: "Eliminar" },
])("names of 200 characters stay inside the card at 320 pixels: $language", async ({ add, remove, ...row }) => {
  await resizePage(phoneWidth);
  const [long, longSkill] = ["G".repeat(200), "S".repeat(200)];
  await renderLibraryScreen({ library: withGroups(groupOf(1, long, longSkill, "C#")) });
  await showLanguage(row);
  const box = page.getByRole("group", { name: long, exact: true });
  const addSkill = button(`${add} ${long}`);
  const inside = box.element().getBoundingClientRect().right - 16;

  expect(rightmostIn(box.element())).toBeLessThanOrEqual(inside);
  expect(addSkill.element().getBoundingClientRect().height).toBeLessThan(50);
  await button(`${remove} ${long}`).click();
  await expect.element(page.getByText(new RegExp(`${long}.+2 `, "u"))).toBeVisible();

  expect(rightmostIn(box.element())).toBeLessThanOrEqual(inside);
  expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(phoneWidth);
});

test("a skill at 320 pixels has 222 pixels beside its disc, and its actions take two rows under it", async () => {
  await resizePage(phoneWidth);
  await renderLibraryScreen({ library: withGroups(languages) });
  const name = card.getByText("C#", { exact: true });
  const actions = ["Edit C#", "Move up C#", "Move down C#", "Delete C#"].map((text) => button(text));
  await expect.element(name).toBeVisible();

  const tops = new Set(actions.map((action) => Math.round(action.element().getBoundingClientRect().top)));

  expect(Math.round(name.element().getBoundingClientRect().width)).toBe(222);
  expect(tops.size).toBe(2);
  expect(Math.min(...tops)).toBeGreaterThanOrEqual(Math.round(name.element().getBoundingClientRect().bottom));
});

test.for([1200, phoneWidth])(
  "the card keeps its skills while the form of the group is open at %i pixels",
  async (width) => {
    await resizePage(width);
    const { textsIn } = await renderLibraryScreen({ library: withGroups(languages, tools) });

    await button("Edit Programming languages").click();

    await expect.element(groupName).toBeVisible();
    const box = page.getByRole("form").element().parentElement?.closest("[role='group']");
    expect(textsIn("skills", "[role='group']:has(form) li p")).toEqual(["C#", "SQL"]);
    for (const name of ["Edit C#", "Move down C#", "Delete SQL", "Add a skill Programming languages"]) {
      await expect.element(button(name)).toBeEnabled();
      expect(box?.contains(button(name).element())).toBe(true);
    }
    expect(box ? rightmostIn(box) : Infinity).toBeLessThanOrEqual((box?.getBoundingClientRect().right ?? 0) - 16);
  },
);
